using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Musa.Messaging;

internal sealed class BusEnMemoria(Channel<IEventoIntegracion> canal) : IBusEventos
{
    // ═══ PASO 11 de 14 (detalle) · [MESSAGING] la hormona entra al torrente
    // Solo la escribe en el Channel y vuelve de inmediato: Ventas no espera a nadie.
    public ValueTask PublicarAsync(IEventoIntegracion evento, CancellationToken ct = default) =>
        canal.Writer.WriteAsync(evento, ct);
}

/// Reparte cada hormona a todos los receptores registrados para su tipo.
internal sealed class DistribuidorEventos(
    Channel<IEventoIntegracion> canal,
    IServiceScopeFactory scopes,
    ILogger<DistribuidorEventos> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // ═══ PASO 13 de 14 · [MESSAGING · OTRO HILO] el distribuidor recibe la hormona
        // Corre en segundo plano (BackgroundService), fuera de la petición HTTP.
        // Busca todos los IReceptor<PedidoCreado> registrados y llama a cada uno.
        await foreach (var evento in canal.Reader.ReadAllAsync(stoppingToken))
        {
            using var scope = scopes.CreateScope();
            var tipoReceptor = typeof(IReceptor<>).MakeGenericType(evento.GetType());
            var manejar = tipoReceptor.GetMethod(nameof(IReceptor<IEventoIntegracion>.ManejarAsync))!;
            foreach (var receptor in scope.ServiceProvider.GetServices(tipoReceptor))
            {
                try
                {
                    // Llama al receptor → PASO 14 en Musa.Notificaciones/NotificacionesModule.cs
                    // Si falla, se registra el error y el pedido igual queda creado.
                    await (Task)manejar.Invoke(receptor, [evento, stoppingToken])!;
                }
                catch (Exception ex)
                {
                    log.LogError(ex, "El receptor {Receptor} falló con {Evento}", receptor!.GetType().Name, evento.GetType().Name);
                }
            }
        }
    }
}

public static class MessagingExtensions
{
    public static IServiceCollection AddBusEnMemoria(this IServiceCollection services)
    {
        services.AddSingleton(Channel.CreateUnbounded<IEventoIntegracion>());
        services.AddSingleton<IBusEventos, BusEnMemoria>();
        services.AddHostedService<DistribuidorEventos>();
        return services;
    }
}
