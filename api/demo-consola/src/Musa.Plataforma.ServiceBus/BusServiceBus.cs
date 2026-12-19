using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Musa.Contratos;
using Musa.Plataforma;

namespace Musa.Plataforma.ServiceBus;

/// <summary>
/// Escena 40 · DC24, el broker GESTIONADO: el mismo IBusDeEventos sobre Azure Service Bus. Sirve igual para el emulador local
/// (Docker) y para Azure real: lo único que cambia es la cadena de conexión, que nunca va en el código (variable de entorno o
/// dotnet user-secrets).
///
/// Cómo se traducen las decisiones ya tomadas (y qué trae el servicio de serie que en RabbitMQ hubo que construir):
///   - Abanico: un TÓPICO «{prefijo}.hormonas»; una SUSCRIPCIÓN por receptor y tipo, filtrada por Subject = tipo.
///   - DC25 · el cuerpo es ContratoHormonas v1; MessageId = EventoId; ApplicationProperties: musa-tipo y musa-version.
///   - DC33 · reintentos: Service Bus CUENTA las entregas (DeliveryCount). Se abandona el mensaje para que vuelva; al llegar
///     al tope de la política, o con una FallaPermanente, se manda a la SUBCOLA DE MUERTOS de esa suscripción (nativa).
///     MaxDeliveryCount de la suscripción = el tope de la política, como red de seguridad del propio servicio.
///   - DC22 · la bandeja de entrada sigue del lado del receptor: el servicio entrega «al menos una vez».
/// </summary>
public sealed class BusServiceBus : IBusDeEventos, IAsyncDisposable
{
    private readonly ServiceBusClient _cliente;
    private readonly ServiceBusAdministrationClient _admin;
    private readonly ServiceBusSender _emisor;
    private readonly IBandejaDeEntrada? _bandeja;
    private readonly PoliticaDeReintentos _politica;
    private readonly ConcurrentDictionary<Type, int> _receptoresPorTipo = new();
    private readonly List<ServiceBusProcessor> _procesadores = [];
    private readonly List<string> _suscripciones = [];
    private int _pendientes;

    public string Topico { get; }

    private BusServiceBus(ServiceBusClient cliente, ServiceBusAdministrationClient admin, string topico, IBandejaDeEntrada? bandeja, PoliticaDeReintentos politica)
    {
        (_cliente, _admin, Topico, _bandeja, _politica) = (cliente, admin, topico, bandeja, politica);
        _emisor = cliente.CreateSender(topico);
    }

    /// <param name="conexion">La de mensajería (AMQP). En el emulador: la cadena pública de desarrollo; en Azure, la del namespace.</param>
    /// <param name="conexionAdministracion">La que permite crear tópicos y suscripciones. En el emulador lleva el puerto 5300; en Azure suele ser la misma.</param>
    public static async Task<BusServiceBus> ConectarAsync(string conexion, string conexionAdministracion, IBandejaDeEntrada? bandeja = null,
                                                          PoliticaDeReintentos? politica = null, string prefijo = "musa", CancellationToken ct = default)
    {
        var admin = new ServiceBusAdministrationClient(conexionAdministracion);
        var topico = $"{prefijo}.hormonas";
        if (!await admin.TopicExistsAsync(topico, ct))
            await admin.CreateTopicAsync(topico, ct);
        return new BusServiceBus(new ServiceBusClient(conexion), admin, topico, bandeja, politica ?? new PoliticaDeReintentos(3, TimeSpan.Zero));
    }

    /// <summary>Como en RabbitMQ: la interfaz nació síncrona; crear la suscripción es E/S y se espera aquí, al arrancar.</summary>
    public void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador) =>
        SuscribirAsync(receptor, manejador).GetAwaiter().GetResult();

    private async Task SuscribirAsync<T>(string receptor, Func<T, CancellationToken, Task> manejador)
    {
        var tipo = typeof(T).Name;
        var suscripcion = NombreDeSuscripcion(receptor, tipo);
        if (!await _admin.SubscriptionExistsAsync(Topico, suscripcion))
            await _admin.CreateSubscriptionAsync(
                new CreateSubscriptionOptions(Topico, suscripcion) { MaxDeliveryCount = _politica.Intentos },
                new CreateRuleOptions("solo-" + tipo, new CorrelationRuleFilter { Subject = tipo }));
        lock (_suscripciones) _suscripciones.Add(suscripcion);
        _receptoresPorTipo.AddOrUpdate(typeof(T), 1, (_, n) => n + 1);

        var procesador = _cliente.CreateProcessor(Topico, suscripcion, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 1, // de a uno: el orden de llegada se respeta por receptor
        });
        procesador.ProcessMessageAsync += async args => await AtenderAsync(receptor, tipo, args, manejador);
        procesador.ProcessErrorAsync += args =>
        {
            Ui.Mal($"{receptor}: error de Service Bus ({args.ErrorSource}): {args.Exception.Message}");
            return Task.CompletedTask;
        };
        lock (_procesadores) _procesadores.Add(procesador);
        await procesador.StartProcessingAsync();
    }

    private async Task AtenderAsync<T>(string receptor, string tipo, ProcessMessageEventArgs args, Func<T, CancellationToken, Task> manejador)
    {
        var mensaje = args.Message;
        T evento;
        try
        {
            evento = (T)ContratoHormonas.Leer(typeof(T), mensaje.Body.ToMemory().Span, mensaje.MessageId);
        }
        catch (JsonException ex) // un sobre ilegible no mejora reintentándolo
        {
            Ui.Mal($"{receptor} no pudo leer un {tipo}: {ex.Message} → muertos");
            await args.DeadLetterMessageAsync(mensaje, "sobre-ilegible", ex.Message);
            Interlocked.Decrement(ref _pendientes);
            return;
        }

        var traceparent = mensaje.ApplicationProperties.TryGetValue(Trazas.Encabezado, out var tp) ? tp as string : null;
        using var tramo = Trazas.Procesar(receptor, evento!, Trazas.Importar(traceparent), "servicebus");
        var hormona = evento as IHormona;
        if (_bandeja is not null && hormona is not null && !await _bandeja.PrimeraVezAsync(receptor, hormona.EventoId))
        {
            Ui.Nota($"{receptor} ignoró un duplicado de {tipo} ({hormona.EventoId.ToString()[..8]})");
            await args.CompleteMessageAsync(mensaje);
            Interlocked.Decrement(ref _pendientes);
            return;
        }

        try
        {
            await manejador(evento, args.CancellationToken);
            await args.CompleteMessageAsync(mensaje);
            Interlocked.Decrement(ref _pendientes);
        }
        catch (Exception ex)
        {
            if (_bandeja is not null && hormona is not null) await _bandeja.OlvidarAsync(receptor, hormona.EventoId);
            var intento = mensaje.DeliveryCount; // lo cuenta Service Bus: 1 en la primera entrega
            if (!_politica.Reintenta(ex, intento))
            {
                var permanente = intento < _politica.Intentos;
                Ui.Mal($"{receptor} falló con {tipo}: {ex.Message}{(permanente ? " (permanente: sin reintentos)" : "")} → subcola de muertos");
                await args.DeadLetterMessageAsync(mensaje, permanente ? "falla-permanente" : "sin-mas-intentos", ex.Message);
                Interlocked.Decrement(ref _pendientes);
                return;
            }
            var espera = _politica.Espera * Math.Pow(2, intento - 1);
            Ui.Nota($"{receptor} falló con {tipo} (intento {intento} de {_politica.Intentos}): {ex.Message}. Reintenta en {espera.TotalMilliseconds:0} ms");
            await Task.Delay(espera);
            await args.AbandonMessageAsync(mensaje); // vuelve a la suscripción con DeliveryCount + 1
        }
    }

    public async ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull
    {
        var tipo = evento.GetType();
        var hormona = evento as IHormona ?? throw new ArgumentException($"{tipo.Name} no es una hormona: no viaja por el broker.", nameof(evento));
        using var tramo = Trazas.Publicar(evento, "servicebus");
        var mensaje = new ServiceBusMessage(ContratoHormonas.Escribir(hormona))
        {
            MessageId = hormona.EventoId.ToString(),
            Subject = tipo.Name, // el filtro de cada suscripción
            ContentType = "application/json",
            ApplicationProperties = { ["musa-tipo"] = ContratoHormonas.NombreDe(tipo), ["musa-version"] = ContratoHormonas.Version },
        };
        if (Trazas.Exportar() is { } traza) mensaje.ApplicationProperties[Trazas.Encabezado] = traza;
        Interlocked.Add(ref _pendientes, _receptoresPorTipo.GetValueOrDefault(tipo));
        try
        {
            await _emisor.SendMessageAsync(mensaje, ct); // vuelve cuando el servicio lo aceptó
        }
        catch
        {
            Interlocked.Add(ref _pendientes, -_receptoresPorTipo.GetValueOrDefault(tipo));
            throw;
        }
    }

    /// <summary>Solo sabe de los receptores de ESTE proceso, como en RabbitMQ.</summary>
    public async Task EsperarInactivoAsync(CancellationToken ct = default)
    {
        while (Volatile.Read(ref _pendientes) > 0)
            await Task.Delay(20, ct);
    }

    /// <summary>Cuenta lo que hay en las subcolas de muertos de las suscripciones de este bus (mirando, sin consumir).</summary>
    public async Task<int> MuertosEnColaAsync(CancellationToken ct = default)
    {
        string[] suscripciones;
        lock (_suscripciones) suscripciones = [.. _suscripciones];
        var total = 0;
        foreach (var s in suscripciones)
        {
            await using var lector = _cliente.CreateReceiver(Topico, s, new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });
            total += (await lector.PeekMessagesAsync(100, cancellationToken: ct)).Count;
        }
        return total;
    }

    /// <summary>Los nombres de suscripción van en ASCII y con largo acotado: «Analítica.PedidoCreado» → «Analitica.PedidoCreado».</summary>
    private static string NombreDeSuscripcion(string receptor, string tipo)
    {
        var limpio = new string(receptor.Normalize(System.Text.NormalizationForm.FormD)
                                        .Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_').ToArray());
        var nombre = $"{limpio}.{tipo}";
        return nombre.Length <= 50 ? nombre : nombre[..50];
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var p in _procesadores) { await p.StopProcessingAsync(); await p.DisposeAsync(); }
        await _emisor.DisposeAsync();
        await _cliente.DisposeAsync();
    }
}
