using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Musa.Catalogo.Contracts;
using Musa.Messaging;
using Musa.Ventas.Contracts;

namespace Musa.Notificaciones;

// Célula simple (procariota): un solo proyecto, sin capas. Reacciona a hormonas; nunca llama a otra célula.

internal sealed class EnviarReciboAlCrearPedido(ILogger<EnviarReciboAlCrearPedido> log) : IReceptor<PedidoCreado>
{
    // ═══ PASO 14 · [célula NOTIFICACIONES] el receptor reacciona a la hormona
    // Ventas nunca supo que esta célula existe: solo publicó PedidoCreado. FIN DEL FLUJO.
    public Task ManejarAsync(PedidoCreado e, CancellationToken ct)
    {
        log.LogInformation("Recibo enviado: pedido {PedidoId}, {Obras} obra(s), total {Total}", e.PedidoId, e.Lineas.Count, e.Total);
        return Task.CompletedTask;
    }
}

internal sealed class AvisarCambioDeEstado(ILogger<AvisarCambioDeEstado> log) : IReceptor<PedidoEstadoCambiado>
{
    public Task ManejarAsync(PedidoEstadoCambiado e, CancellationToken ct)
    {
        log.LogInformation("Aviso al cliente {ClienteId}: su pedido {PedidoId} pasó de «{Anterior}» a «{Nuevo}»", e.ClienteId, e.PedidoId, e.Anterior, e.Nuevo);
        return Task.CompletedTask;
    }
}

internal sealed class PedirReposicion(ILogger<PedirReposicion> log) : IReceptor<StockAgotado>
{
    public Task ManejarAsync(StockAgotado e, CancellationToken ct)
    {
        log.LogWarning("Reponer: la obra {ProductoId} «{Nombre}» se quedó sin stock", e.ProductoId, e.Nombre);
        return Task.CompletedTask;
    }
}

/// <summary>Una entrada de la auditoría de precios (el trigger AFTER UPDATE del ejercicio 74, hecho con una hormona).</summary>
public sealed record EntradaDeAuditoria(int ProductoId, string Nombre, decimal PrecioAnterior, decimal PrecioNuevo, DateTime FechaUtc);

/// <summary>
/// El ejercicio 74 sin trigger: Catálogo libera PrecioActualizado y esta célula lo anota. Ventaja: Catálogo no sabe que
/// existe una auditoría (se puede agregar o quitar sin tocarlo). Diferencia con el trigger: el trigger ve TODOS los UPDATE,
/// incluso los hechos a mano en SSMS; la hormona solo los que pasan por el organismo. Cada técnica protege otra cosa.
/// </summary>
public sealed class BitacoraDePrecios : IReceptor<PrecioActualizado>
{
    private readonly ConcurrentQueue<EntradaDeAuditoria> _entradas = new();

    public IReadOnlyCollection<EntradaDeAuditoria> Entradas => [.. _entradas.Reverse()];

    public Task ManejarAsync(PrecioActualizado e, CancellationToken ct)
    {
        _entradas.Enqueue(new EntradaDeAuditoria(e.ProductoId, e.Nombre, e.Anterior, e.Nuevo, e.OcurridoEnUtc));
        while (_entradas.Count > 500) _entradas.TryDequeue(out _);
        return Task.CompletedTask;
    }
}

public static class NotificacionesModule
{
    public static IServiceCollection AddNotificaciones(this IServiceCollection services)
    {
        services.AddSingleton<BitacoraDePrecios>();
        return services.AddScoped<IReceptor<PedidoCreado>, EnviarReciboAlCrearPedido>()
                       .AddScoped<IReceptor<PedidoEstadoCambiado>, AvisarCambioDeEstado>()
                       .AddScoped<IReceptor<StockAgotado>, PedirReposicion>()
                       .AddScoped<IReceptor<PrecioActualizado>>(sp => sp.GetRequiredService<BitacoraDePrecios>());
    }
}
