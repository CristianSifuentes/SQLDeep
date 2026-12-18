using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Musa.Messaging;
using Musa.Ventas.Contracts;

namespace Musa.Notificaciones;

// Célula simple (procariota): un solo proyecto, sin capas.
internal sealed class EnviarReciboAlCrearPedido(ILogger<EnviarReciboAlCrearPedido> log) : IReceptor<PedidoCreado>
{
    // ═══ PASO 14 de 14 · [célula NOTIFICACIONES] el receptor reacciona a la hormona
    // Ventas nunca supo que esta célula existe: solo publicó PedidoCreado. FIN DEL FLUJO.
    public Task ManejarAsync(PedidoCreado e, CancellationToken ct)
    {
        log.LogInformation("Recibo enviado: pedido {PedidoId}, {Obras} obra(s), total {Total}", e.PedidoId, e.Lineas.Count, e.Total);
        return Task.CompletedTask;
    }
}

public static class NotificacionesModule
{
    public static IServiceCollection AddNotificaciones(this IServiceCollection services) =>
        services.AddScoped<IReceptor<PedidoCreado>, EnviarReciboAlCrearPedido>();
}
