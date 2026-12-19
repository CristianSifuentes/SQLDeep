using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>
/// Segregación de interfaces: la geografía es un contrato aparte; no engordamos ILectorCatalogo
/// ni obligamos a quien solo lee productos a conocer subdivisiones.
/// </summary>
public interface ILectorGeografia
{
    Task<IReadOnlyList<Subdivision>> SubdivisionesAsync(CancellationToken ct = default);

    /// <summary>Traduce la Ciudad (texto libre) a una subdivisión. Null si el país no se reporta por subdivisión.</summary>
    Task<Subdivision?> ResolverAsync(int paisId, string? ciudad, CancellationToken ct = default);
}

/// <summary>
/// v1 en memoria: la base Musa todavía no tiene tabla Subdivisiones y el demo no escribe en ella.
/// En producción serían dos tablas: Subdivisiones y MapeoCiudades (PaisID, Ciudad → SubdivisionID).
/// </summary>
public sealed class GeografiaEnMemoria : ILectorGeografia
{
    private static readonly Subdivision[] Subdivisiones =
    [
        new(1, 2, "CL-RM", "Metropolitana de Santiago", "Región"),
        new(2, 2, "CL-VS", "Valparaíso", "Región"),
        new(3, 2, "CL-BI", "Biobío", "Región"),
        new(4, 2, "CL-AN", "Antofagasta", "Región"),
        new(5, 10, "EC-P", "Pichincha", "Provincia"),
        new(6, 10, "EC-G", "Guayas", "Provincia"),
        new(7, 10, "EC-M", "Manabí", "Provincia"),
    ];

    // La llave es (país, ciudad), nunca solo la ciudad: en Musa "Santiago" existe en Chile y en Panamá.
    private static readonly Dictionary<(int PaisId, string Ciudad), int> MapeoCiudades = new(new ComparadorCiudad())
    {
        [(2, "Santiago")] = 1,
        [(2, "Valparaíso")] = 2,
        [(2, "Concepción")] = 3,
        [(2, "Antofagasta")] = 4,
        [(10, "Quito")] = 5,
        [(10, "Guayaquil")] = 6,
        [(10, "Manta")] = 7,
    };

    public Task<IReadOnlyList<Subdivision>> SubdivisionesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Subdivision>>(Subdivisiones);

    public Task<Subdivision?> ResolverAsync(int paisId, string? ciudad, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(ciudad) || !MapeoCiudades.TryGetValue((paisId, ciudad.Trim()), out var id))
            return Task.FromResult<Subdivision?>(null);
        return Task.FromResult<Subdivision?>(Subdivisiones.First(s => s.SubdivisionId == id));
    }

    private sealed class ComparadorCiudad : IEqualityComparer<(int PaisId, string Ciudad)>
    {
        public bool Equals((int PaisId, string Ciudad) a, (int PaisId, string Ciudad) b) =>
            a.PaisId == b.PaisId && string.Equals(a.Ciudad, b.Ciudad, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((int PaisId, string Ciudad) x) =>
            HashCode.Combine(x.PaisId, StringComparer.OrdinalIgnoreCase.GetHashCode(x.Ciudad));
    }
}
