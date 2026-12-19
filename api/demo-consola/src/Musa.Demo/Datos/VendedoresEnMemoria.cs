using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>Lectura de vendedores (futura tabla Vendedores). Interfaz nueva y aparte: nada existente la necesita.</summary>
public interface ILectorVendedores
{
    Task<IReadOnlyList<Vendedor>> VendedoresAsync(CancellationToken ct = default);
}

/// <summary>
/// En memoria aunque se use MUSA_CONN: la base Musa no tiene tabla Vendedores y el demo nunca escribe en ella.
/// Musa (#1) es real: es la tienda de siempre. La galería (#2) es un EJEMPLO, con una comisión de ejemplo.
/// </summary>
public sealed class VendedoresEnMemoria : ILectorVendedores
{
    public const int GaleriaDeEjemplo = 2;

    private static readonly Vendedor[] Vendedores =
    [
        new(Vendedor.MusaId, "Musa", 1, 0m),
        new(GaleriaDeEjemplo, "Galería Cerro Alegre (ejemplo)", 2, 0.20m),
    ];

    public Task<IReadOnlyList<Vendedor>> VendedoresAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Vendedor>>(Vendedores);
}
