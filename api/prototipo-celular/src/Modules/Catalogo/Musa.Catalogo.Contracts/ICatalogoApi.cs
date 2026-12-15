using Musa.SharedKernel;

namespace Musa.Catalogo.Contracts;

/// MEMBRANA de Catálogo: lo único que otras células pueden pedirle.
public interface ICatalogoApi
{
    Task<Result<ObraEnVenta>> ObtenerObraAsync(int productoId, CancellationToken ct);
}

/// DTO de la membrana: no expone la entidad interna.
public sealed record ObraEnVenta(int ProductoId, string Nombre, decimal Precio);
