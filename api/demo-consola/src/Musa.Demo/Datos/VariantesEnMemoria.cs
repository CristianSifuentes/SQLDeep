using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>
/// Lectura de variantes (futura tabla Variantes). Interfaz NUEVA y aparte: ILectorCatalogo no se tocó,
/// y quien solo lista el catálogo (reportes, Rx, cotizador) no carga con variantes (segregación de interfaces).
/// </summary>
public interface ILectorVariantes
{
    Task<IReadOnlyList<Variante>> VariantesAsync(CancellationToken ct = default);
}

/// <summary>
/// Expandir sin romper: las variantes explícitas se cargan como DATOS y todo producto sin variantes
/// recibe su variante única (el "relleno" de la migración, hecho en código). Vive en memoria aunque se use
/// MUSA_CONN, porque la base Musa no tiene tabla Variantes y el demo nunca escribe en ella.
/// </summary>
public sealed class VariantesEnMemoria(ILectorCatalogo catalogo) : ILectorVariantes
{
    /// <summary>Primera variante nueva. Las 1–999 quedan para las que heredan el id del producto.</summary>
    public const int PrimeraNueva = 1001;

    private static Dictionary<string, string> Atributo(string clave, string valor) => new() { [clave] = valor };

    // Precios y stock de las variantes NUEVAS son de ejemplo: en un caso real los fija el cliente.
    private static readonly Variante[] Explicitas =
    [
        // El bloc ya escondía su formato en el nombre ("… A4"). El A4 conserva el id 22: es el que se vende desde siempre.
        new(22, 22, "MAT-003", "Bloc de Acuarela 300 g", Atributo("formato", "A4"), 22.99m, 180),
        new(1001, 22, "MAT-003-A3", "Bloc de Acuarela 300 g", Atributo("formato", "A3"), 34.99m, 60),

        // El lienzo, igual: "50x70" era una variante escrita en el nombre.
        new(23, 23, "MAT-004", "Lienzo con Bastidor", Atributo("medida", "50x70"), 24.99m, 274),
        new(1002, 23, "MAT-004-70100", "Lienzo con Bastidor", Atributo("medida", "70x100"), 39.99m, 90),

        // Arte: la misma obra como original y como reproducción. El stock 399 del "original" viene tal cual de Musa
        // y contradice "obras originales": es una pregunta para el cliente, no algo que el código decida.
        new(1, 1, "PINT-001", "Óleo Atardecer en los Andes", Atributo("edición", "original"), 2299.99m, 399),
        new(1003, 1, "PINT-001-GIC-A3", "Óleo Atardecer en los Andes", Atributo("edición", "lámina giclée A3"), 89.99m, 50),
    ];

    public async Task<IReadOnlyList<Variante>> VariantesAsync(CancellationToken ct = default)
    {
        var productos = await catalogo.ProductosAsync(ct);
        var existentes = productos.Select(p => p.ProductoId).ToHashSet();

        // La FK en código: una variante cuyo producto no está en el catálogo (inactivo, o fuera de la muestra en memoria) no se ofrece.
        var explicitas = Explicitas.Where(v => existentes.Contains(v.ProductoId)).ToList();
        var conVariantes = explicitas.Select(v => v.ProductoId).ToHashSet();

        return [.. explicitas.Concat(productos.Where(p => !conVariantes.Contains(p.ProductoId)).Select(Variante.Unica))
                             .OrderBy(v => v.ProductoId).ThenBy(v => v.VarianteId)];
    }
}
