using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Musa.Messaging;

internal sealed class BusEnMemoria(Channel<IEventoIntegracion> canal) : IBusEventos
{
    // ═══ PASO 11 (detalle) · [MESSAGING] la hormona entra al torrente
    // Solo la escribe en el Channel y vuelve de inmediato: Ventas no espera a nadie.
    public ValueTask PublicarAsync(IEventoIntegracion evento, CancellationToken ct = default) =>
        canal.Writer.WriteAsync(evento, ct);
}

/// <summary>Reparte cada hormona a todos los receptores registrados para su tipo.</summary>
internal sealed class DistribuidorEventos(
    Channel<IEventoIntegracion> canal,
    IServiceScopeFactory scopes,
    Microscopio microscopio,
    ILogger<DistribuidorEventos> log) : BackgroundService
{
    /// <summary>
    /// Llamar a IReceptor&lt;T&gt;.ManejarAsync cuando T solo se conoce en ejecución. La primera versión usaba
    /// MethodInfo.Invoke en CADA evento (reflexión: lenta, y empaqueta los argumentos en un object[]). Ahora, la primera
    /// vez que llega un tipo de hormona se COMPILA un delegado con árboles de expresión:
    ///     (object receptor, IEventoIntegracion e, CancellationToken ct) => ((IReceptor&lt;T&gt;)receptor).ManejarAsync((T)e, ct)
    /// y se guarda. Desde el segundo evento, la llamada cuesta lo mismo que una llamada escrita a mano.
    /// </summary>
    private static readonly ConcurrentDictionary<Type, (Type Receptor, Func<object, IEventoIntegracion, CancellationToken, Task> Invocar)> Cache = new();

    private static (Type, Func<object, IEventoIntegracion, CancellationToken, Task>) Compilar(Type tipoEvento)
    {
        var tipoReceptor = typeof(IReceptor<>).MakeGenericType(tipoEvento);
        var receptor = Expression.Parameter(typeof(object), "receptor");
        var evento = Expression.Parameter(typeof(IEventoIntegracion), "e");
        var ct = Expression.Parameter(typeof(CancellationToken), "ct");
        var llamada = Expression.Call(Expression.Convert(receptor, tipoReceptor),
                                      tipoReceptor.GetMethod(nameof(IReceptor<IEventoIntegracion>.ManejarAsync))!,
                                      Expression.Convert(evento, tipoEvento), ct);
        return (tipoReceptor, Expression.Lambda<Func<object, IEventoIntegracion, CancellationToken, Task>>(llamada, receptor, evento, ct).Compile());
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // ═══ PASO 13 · [MESSAGING · OTRO HILO] el distribuidor recibe la hormona
        // Corre en segundo plano (BackgroundService), fuera de la petición HTTP.
        await foreach (var evento in canal.Reader.ReadAllAsync(stoppingToken))
        {
            microscopio.Observar(evento);                                   // el escritorio la ve pasar (SSE)
            var (tipoReceptor, invocar) = Cache.GetOrAdd(evento.GetType(), Compilar);
            using var scope = scopes.CreateScope();
            foreach (var receptor in scope.ServiceProvider.GetServices(tipoReceptor))
            {
                try
                {
                    // Llama al receptor → PASO 14 en Musa.Notificaciones/NotificacionesModule.cs
                    // Si falla, se registra el error y el pedido igual queda creado: una célula enferma no tumba al organismo.
                    await invocar(receptor!, evento, stoppingToken);
                }
                catch (Exception ex)
                {
                    log.LogError(ex, "El receptor {Receptor} falló con {Evento}", receptor!.GetType().Name, evento.GetType().Name);
                }
            }
        }
    }
}

/// <summary>
/// Lo que el microscopio muestra de cada hormona. Evento es «object» a propósito: System.Text.Json serializa según el tipo
/// DECLARADO; con IEventoIntegracion solo escribiría Id y OcurridoEnUtc. Con object, usa el tipo REAL (PedidoCreado…).
/// </summary>
public sealed record Avistamiento(long Numero, string Hormona, DateTime OcurridoEnUtc, object Evento);

/// <summary>
/// El MICROSCOPIO: deja mirar el torrente sanguíneo sin intervenir. Cada espectador (una pestaña con el escritorio
/// abierto) recibe su propio Channel ACOTADO con BoundedChannelFullMode.DropOldest: si un espectador es lento, pierde las
/// hormonas más viejas, pero NUNCA frena al distribuidor ni a los demás. Contrapresión sin bloqueo.
/// Además guarda las últimas 50 para quien llega tarde.
/// </summary>
public sealed class Microscopio
{
    private readonly ConcurrentDictionary<Guid, Channel<Avistamiento>> _espectadores = new();
    private readonly ConcurrentQueue<Avistamiento> _recientes = new();
    private long _numero;

    public long Observadas => Interlocked.Read(ref _numero);

    public IReadOnlyCollection<Avistamiento> Recientes => [.. _recientes];

    internal void Observar(IEventoIntegracion evento)
    {
        var avistamiento = new Avistamiento(Interlocked.Increment(ref _numero), evento.GetType().Name, evento.OcurridoEnUtc, evento);
        _recientes.Enqueue(avistamiento);
        while (_recientes.Count > 50) _recientes.TryDequeue(out _);
        foreach (var canal in _espectadores.Values) canal.Writer.TryWrite(avistamiento);   // TryWrite nunca espera
    }

    /// <summary>
    /// Un ITERADOR ASÍNCRONO (async + yield return = IAsyncEnumerable). [EnumeratorCancellation] conecta el token de
    /// WithCancellation/await foreach con este método: cuando el navegador cierra la conexión SSE, el bucle termina y el
    /// finally quita al espectador.
    /// </summary>
    public async IAsyncEnumerable<Avistamiento> MirarAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var canal = Channel.CreateBounded<Avistamiento>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
        _espectadores[id] = canal;
        try
        {
            await foreach (var a in canal.Reader.ReadAllAsync(ct)) yield return a;
        }
        finally
        {
            _espectadores.TryRemove(id, out _);
        }
    }
}

public static class MessagingExtensions
{
    public static IServiceCollection AddBusEnMemoria(this IServiceCollection services)
    {
        services.AddSingleton(Channel.CreateUnbounded<IEventoIntegracion>());
        services.AddSingleton<IBusEventos, BusEnMemoria>();
        services.AddSingleton<Microscopio>();
        services.AddHostedService<DistribuidorEventos>();
        return services;
    }
}
