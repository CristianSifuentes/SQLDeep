using Musa.Messaging;

namespace Musa.Ventas.Contracts;

/// HORMONA que Ventas libera por su membrana. Hecho en pasado, inmutable.
public sealed record PedidoCreado(int PedidoId, int ClienteId, decimal Total, IReadOnlyList<LineaVendida> Lineas)
    : IEventoIntegracion
{
    public Guid Id { get; } = Guid.CreateVersion7();
    public DateTime OcurridoEnUtc { get; } = DateTime.UtcNow;
}

public sealed record LineaVendida(int ProductoId, int Cantidad, decimal PrecioUnitario);

/// HORMONA: un pedido pasó de un estado a otro (Enviado, Completado, Cancelado).
public sealed record PedidoEstadoCambiado(int PedidoId, int ClienteId, string Anterior, string Nuevo) : IEventoIntegracion
{
    public Guid Id { get; } = Guid.CreateVersion7();
    public DateTime OcurridoEnUtc { get; } = DateTime.UtcNow;
}
