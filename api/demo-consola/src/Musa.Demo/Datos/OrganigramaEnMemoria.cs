using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>
/// Contrato aparte (segregación de interfaces): quien lee productos no tiene por qué saber del organigrama.
/// </summary>
public interface ILectorOrganigrama
{
    /// <summary>Lo que sería la columna Empleados.JefeID.</summary>
    Task<IReadOnlyList<RelacionJefe>> RelacionesAsync(CancellationToken ct = default);

    /// <summary>Puestos que el organigrama necesita y que hoy no existen en Musa.</summary>
    Task<IReadOnlyList<Empleado>> PuestosNuevosAsync(CancellationToken ct = default);
}

/// <summary>
/// v1 en memoria: Musa no tiene Empleados.JefeID y el demo no escribe en la base.
/// Empleados REALES de Argentina, Chile y Ecuador; solo la Dirección Regional es nueva.
/// Por sucursal hay 2 empleados (árbol de 1 nivel), así que el árbol se arma a nivel REGIONAL.
/// </summary>
public sealed class OrganigramaEnMemoria : ILectorOrganigrama
{
    public const int DireccionRegional = 1001;

    private static readonly Empleado[] PuestosNuevos =
    [
        new(DireccionRegional, "Elena", "Paredes", 1, "Directora Regional"), // sede: Buenos Aires Centro
    ];

    private static readonly RelacionJefe[] Relaciones =
    [
        new(DireccionRegional, null),
        // Argentina: la rama más profunda
        new(1, DireccionRegional),  // Carlos García · Gerente de Sucursal (BA Centro)
        new(2, 1),                  // María López · Jefe de Ventas (Palermo)
        new(21, 2),                 // Carlos García · Vendedor Senior (BA Centro)
        new(22, 21),                // María López · Vendedor Junior (Palermo)
        new(3, 2),                  // Juan Martínez · Vendedor Senior (Córdoba)
        new(23, 3),                 // Juan Martínez · Cajero (Córdoba)
        // Chile
        new(25, DireccionRegional), // Luis González · Gerente de Sucursal (Providencia)
        new(4, 25),                 // Ana Rodríguez · Vendedor Junior (Santiago Centro)
        new(24, 25),                // Ana Rodríguez · Asesor de Cliente (Santiago Centro)
        new(5, 25),                 // Luis González · Cajero (Providencia)
        // Ecuador
        new(37, DireccionRegional), // Alejandro Díaz · Gerente de Sucursal (Quito)
        new(38, 37),                // Lucía Cruz · Jefe de Ventas (Guayaquil)
        new(18, 38),                // Lucía Cruz · Asesor de Cliente (Guayaquil)
        new(17, 37),                // Alejandro Díaz · Cajero (Quito)
    ];

    public Task<IReadOnlyList<RelacionJefe>> RelacionesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RelacionJefe>>(Relaciones);

    public Task<IReadOnlyList<Empleado>> PuestosNuevosAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Empleado>>(PuestosNuevos);
}
