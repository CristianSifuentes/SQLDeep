using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>Lectura de creadores y autorías (futuras tablas Creadores y Autorias). Interfaz nueva; nada existente la necesita.</summary>
public interface ILectorCreadores
{
    Task<IReadOnlyList<Creador>> CreadoresAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Autoria>> AutoriasAsync(CancellationToken ct = default);
}

/// <summary>
/// Solo lo que se sabe con certeza, cargado como datos y revisado a mano, no extraído de los nombres:
/// Gombrich escribió "La historia del arte", Berger "Modos de ver" y Frida Kahlo escribió y dibujó su diario.
/// "Botero - Obra Completa" NO se carga: Botero es el tema del libro, no su autor (pregunta abierta G8).
/// Las obras de arte de Musa quedan sin creador: los datos no dicen quién las hizo, y no se inventa.
/// En memoria aunque se use MUSA_CONN: la base no tiene estas tablas y el demo nunca escribe en ella.
/// </summary>
public sealed class CreadoresEnMemoria(ILectorCatalogo catalogo) : ILectorCreadores
{
    private static readonly Creador[] Creadores =
    [
        new(1, "Ernst Gombrich"),
        new(2, "Frida Kahlo"),
        new(3, "John Berger"),
    ];

    private static readonly Autoria[] Todas =
    [
        new(29, 1, RolCreador.Autor),
        new(30, 2, RolCreador.Autor),
        new(30, 2, RolCreador.Artista),
        new(31, 3, RolCreador.Autor),
    ];

    public Task<IReadOnlyList<Creador>> CreadoresAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Creador>>(Creadores);

    /// <summary>La FK en código: solo las autorías de productos que están en el catálogo (la muestra en memoria tiene 12 de 39).</summary>
    public async Task<IReadOnlyList<Autoria>> AutoriasAsync(CancellationToken ct = default)
    {
        var existentes = (await catalogo.ProductosAsync(ct)).Select(p => p.ProductoId).ToHashSet();
        return [.. Todas.Where(a => existentes.Contains(a.ProductoId))];
    }
}
