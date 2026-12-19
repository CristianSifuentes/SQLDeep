using Musa.Contratos;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Musa.Plataforma;

/// <summary>
/// Escena 30 · el mismo IBusDeEventos, ahora sobre un broker de verdad (RabbitMQ). Es un ADAPTADOR, como PaisesRestCountries:
/// nada de Dominio, Aplicacion ni los receptores sabe que existe. Cambiar de transporte = esta clase + una línea en Program.cs.
///
/// Cómo se traducen las decisiones ya tomadas:
///   - DC21 · el sobre: EventoId viaja como MessageId, el nombre del contrato como Type («musa.pedido.creado»),
///     la versión en el encabezado «musa-version» y el cuerpo según ContratoHormonas (DC25, escena 33).
///   - DC22 · la bandeja de entrada sigue del lado del receptor: el broker garantiza «al menos una vez», no «exactamente una».
///   - DC33 · reintentos: el adaptador republica una copia a la misma cola con el encabezado «musa-entrega» (el conteo propio
///     del broker no es portable entre versiones); en el último intento la rechaza sin reencolar y el BROKER la manda al
///     dead-letter exchange. Costo: el reintento va al final de la cola de ESE receptor (los demás no se enteran).
///   - Confirmaciones del publicador: PublicarAsync no vuelve hasta que el broker confirma; si no, lanza (y la bandeja de
///     salida de la escena 27 lo reintenta).
/// Topología: exchange topic «{prefijo}.hormonas» (routing key = tipo de hormona), una cola por receptor y tipo,
/// y «{prefijo}.muertos» para lo que se rinde.
/// </summary>
public sealed class BusRabbitMq : IBusDeEventos, IAsyncDisposable
{
    private readonly IConnection _conexion;
    private readonly IChannel _publicador;
    private readonly SemaphoreSlim _turnoPublicar = new(1, 1); // un canal no se comparte entre publicaciones simultáneas
    private readonly IBandejaDeEntrada? _bandeja;
    private readonly PoliticaDeReintentos _politica;
    private readonly string _prefijo;
    private readonly ConcurrentDictionary<Type, int> _receptoresPorTipo = new();
    private readonly List<IChannel> _consumidores = [];
    private int _pendientes;

    private string Hormonas => $"{_prefijo}.hormonas";
    public string ColaDeMuertos => $"{_prefijo}.muertos";

    private BusRabbitMq(IConnection conexion, IChannel publicador, IBandejaDeEntrada? bandeja, PoliticaDeReintentos politica, string prefijo)
    {
        (_conexion, _publicador, _bandeja, _politica, _prefijo) = (conexion, publicador, bandeja, politica, prefijo);
    }

    public static async Task<BusRabbitMq> ConectarAsync(Uri amqp, IBandejaDeEntrada? bandeja = null, PoliticaDeReintentos? politica = null,
                                                        string prefijo = "musa", CancellationToken ct = default)
    {
        var conexion = await new ConnectionFactory { Uri = amqp, ClientProvidedName = "musa-demo" }.CreateConnectionAsync(ct);
        var publicador = await conexion.CreateChannelAsync(new CreateChannelOptions(publisherConfirmationsEnabled: true,
                                                                                    publisherConfirmationTrackingEnabled: true), ct);
        var bus = new BusRabbitMq(conexion, publicador, bandeja, politica ?? new PoliticaDeReintentos(3, TimeSpan.Zero), prefijo);
        await publicador.ExchangeDeclareAsync(bus.Hormonas, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
        await publicador.ExchangeDeclareAsync(bus.ColaDeMuertos, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: ct);
        await publicador.QueueDeclareAsync(bus.ColaDeMuertos, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await publicador.QueueBindAsync(bus.ColaDeMuertos, bus.ColaDeMuertos, routingKey: "", cancellationToken: ct);
        return bus;
    }

    /// <summary>
    /// La interfaz es síncrona (nació en memoria). Declarar la cola y empezar a consumir es E/S, así que aquí se espera:
    /// solo ocurre al arrancar, en la raíz de composición. Deuda escrita: un ISuscriptor asíncrono si esto crece.
    /// </summary>
    public void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador) =>
        SuscribirAsync(receptor, manejador).GetAwaiter().GetResult();

    private async Task SuscribirAsync<T>(string receptor, Func<T, CancellationToken, Task> manejador)
    {
        var tipo = typeof(T).Name;
        var cola = $"{_prefijo}.{receptor}.{tipo}";
        var canal = await _conexion.CreateChannelAsync();
        lock (_consumidores) _consumidores.Add(canal);

        await canal.QueueDeclareAsync(cola, durable: true, exclusive: false, autoDelete: false, arguments: new Dictionary<string, object?>
        {
            ["x-queue-type"] = "quorum",                    // replicada y durable: lo recomendado para no perder mensajes
            ["x-dead-letter-exchange"] = ColaDeMuertos,     // un rechazo sin reencolar va aquí
        });
        await canal.QueueBindAsync(cola, Hormonas, routingKey: tipo);
        await canal.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false); // de a uno: el orden de llegada se respeta
        _receptoresPorTipo.AddOrUpdate(typeof(T), 1, (_, n) => n + 1);

        var consumidor = new AsyncEventingBasicConsumer(canal);
        consumidor.ReceivedAsync += async (_, entrega) =>
        {
            T evento;
            try
            {
                evento = (T)ContratoHormonas.Leer(typeof(T), entrega.Body.Span, entrega.BasicProperties.MessageId); // v1 y v0
            }
            catch (JsonException ex) // un sobre ilegible no mejora reintentándolo: directo a muertos
            {
                Ui.Mal($"{receptor} no pudo leer un {tipo}: {ex.Message} → {ColaDeMuertos}");
                await canal.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: false);
                Interlocked.Decrement(ref _pendientes);
                return;
            }
            using var tramo = Trazas.Procesar(receptor, evento!, Trazas.Importar(Texto(entrega.BasicProperties, Trazas.Encabezado)), "rabbitmq");
            var hormona = evento as IHormona;
            if (_bandeja is not null && hormona is not null && !await _bandeja.PrimeraVezAsync(receptor, hormona.EventoId))
            {
                Ui.Nota($"{receptor} ignoró un duplicado de {tipo} ({hormona.EventoId.ToString()[..8]})");
                await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false);
                Interlocked.Decrement(ref _pendientes);
                return;
            }
            try
            {
                await manejador(evento, CancellationToken.None);
                await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false);
                Interlocked.Decrement(ref _pendientes);
            }
            catch (Exception ex)
            {
                if (_bandeja is not null && hormona is not null) await _bandeja.OlvidarAsync(receptor, hormona.EventoId);
                var intento = Intento(entrega.BasicProperties);
                if (!_politica.Reintenta(ex, intento))
                {
                    var permanente = intento < _politica.Intentos;
                    Ui.Mal($"{receptor} falló con {tipo}: {ex.Message}{(permanente ? " (permanente: sin reintentos)" : "")} → {ColaDeMuertos}");
                    await canal.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: false); // el broker la manda a muertos
                    Interlocked.Decrement(ref _pendientes);
                    return;
                }
                var espera = _politica.Espera * Math.Pow(2, intento - 1);
                Ui.Nota($"{receptor} falló con {tipo} (intento {intento} de {_politica.Intentos}): {ex.Message}. Reintenta en {espera.TotalMilliseconds:0} ms");
                await Task.Delay(espera);
                try
                {
                    await Republicar(cola, entrega, intento + 1); // primero la copia, confirmada por el broker…
                    await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false); // …después se suelta el original
                }
                catch (Exception) // si no se pudo republicar, que el broker la reentregue tal cual: no se pierde
                {
                    await canal.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: true);
                }
            }
        };
        await canal.BasicConsumeAsync(cola, autoAck: false, consumidor);
    }

    public async ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull
    {
        var tipo = evento.GetType();
        var hormona = evento as IHormona ?? throw new ArgumentException($"{tipo.Name} no es una hormona: no viaja por el broker.", nameof(evento));
        using var tramo = Trazas.Publicar(evento, "rabbitmq");
        var propiedades = new BasicProperties
        {
            MessageId = hormona.EventoId.ToString(),
            Type = ContratoHormonas.NombreDe(tipo),
            ContentType = "application/json",
            Persistent = true,
            Headers = new Dictionary<string, object?> { ["musa-version"] = ContratoHormonas.Version, [Trazas.Encabezado] = Trazas.Exportar() },
        };
        var cuerpo = ContratoHormonas.Escribir(hormona); // routing key: el nombre del tipo, como antes (las colas no cambian)
        Interlocked.Add(ref _pendientes, _receptoresPorTipo.GetValueOrDefault(tipo));

        await _turnoPublicar.WaitAsync(ct);
        try
        {
            // Con confirmaciones activas, esto espera el ack del broker y lanza PublishException si lo rechaza.
            await _publicador.BasicPublishAsync(Hormonas, tipo.Name, mandatory: false, propiedades, cuerpo, ct);
        }
        catch
        {
            Interlocked.Add(ref _pendientes, -_receptoresPorTipo.GetValueOrDefault(tipo));
            throw;
        }
        finally
        {
            _turnoPublicar.Release();
        }
    }

    /// <summary>Solo sabe de los receptores de ESTE proceso: con un broker, el publicador no conoce a los demás (y está bien).</summary>
    public async Task EsperarInactivoAsync(CancellationToken ct = default)
    {
        while (Volatile.Read(ref _pendientes) > 0)
            await Task.Delay(20, ct);
    }

    public async Task<uint> MuertosEnColaAsync(CancellationToken ct = default) => await _publicador.MessageCountAsync(ColaDeMuertos, ct);

    /// <summary>RabbitMQ entrega los encabezados de texto como bytes.</summary>
    private static string? Texto(IReadOnlyBasicProperties p, string nombre) =>
        p.Headers?.TryGetValue(nombre, out var v) == true ? v switch { byte[] b => System.Text.Encoding.UTF8.GetString(b), string s => s, _ => null } : null;

    private static int Intento(IReadOnlyBasicProperties p) =>
        p.Headers?.TryGetValue("musa-entrega", out var n) == true ? Convert.ToInt32(n) : 1;

    /// <summary>La copia va por el exchange por defecto directo a la cola de ESE receptor: los demás no la reciben otra vez.</summary>
    private async Task Republicar(string cola, BasicDeliverEventArgs entrega, int intento)
    {
        var propiedades = new BasicProperties(entrega.BasicProperties)
        {
            Headers = new Dictionary<string, object?>(entrega.BasicProperties.Headers ?? new Dictionary<string, object?>()) { ["musa-entrega"] = intento },
        };
        await _turnoPublicar.WaitAsync();
        try { await _publicador.BasicPublishAsync("", cola, mandatory: false, propiedades, entrega.Body); }
        finally { _turnoPublicar.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var canal in _consumidores) await canal.CloseAsync();
        await _publicador.CloseAsync();
        await _conexion.CloseAsync();
        _conexion.Dispose();
    }
}
