using Musa.Messaging;
using Musa.SharedKernel;

namespace Musa.Catalogo.Contracts;

/// MEMBRANA de Catálogo: lo único que otras células pueden pedirle.
public interface ICatalogoApi
{
    Task<Result<ObraEnVenta>> ObtenerObraAsync(int productoId, CancellationToken ct);

    /// <summary>
    /// Reserva el stock de TODAS las líneas o de ninguna (todo o nada, como la transacción del ejercicio 72), sin
    /// sobreventa aunque dos cajeros vendan la última unidad a la vez (ejercicio 95). Devuelve el precio de HOY de cada obra.
    /// </summary>
    Task<Result<IReadOnlyList<ObraReservada>>> ReservarAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct);

    /// <summary>La COMPENSACIÓN: devuelve al stock lo reservado (si el pedido no se pudo guardar o se canceló).</summary>
    Task LiberarAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct);
}

/// DTO de la membrana: no expone la entidad interna.
public sealed record ObraEnVenta(int ProductoId, string Nombre, decimal Precio);

public sealed record LineaAReservar(int ProductoId, int Cantidad);
public sealed record ObraReservada(int ProductoId, string Nombre, decimal PrecioUnitario, int Cantidad, int StockRestante);

// ── Hormonas que Catálogo libera por su membrana ──
public sealed record PrecioActualizado(int ProductoId, string Nombre, decimal Anterior, decimal Nuevo) : IEventoIntegracion
{
    public Guid Id { get; } = Guid.CreateVersion7();
    public DateTime OcurridoEnUtc { get; } = DateTime.UtcNow;
}

public sealed record StockAgotado(int ProductoId, string Nombre) : IEventoIntegracion
{
    public Guid Id { get; } = Guid.CreateVersion7();
    public DateTime OcurridoEnUtc { get; } = DateTime.UtcNow;
}

public sealed record ObraCatalogada(int ProductoId, string Codigo, string Nombre) : IEventoIntegracion
{
    public Guid Id { get; } = Guid.CreateVersion7();
    public DateTime OcurridoEnUtc { get; } = DateTime.UtcNow;
}
