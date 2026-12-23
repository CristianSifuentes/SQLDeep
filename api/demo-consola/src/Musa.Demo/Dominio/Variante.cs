namespace Musa.Demo.Dominio;

// Escena 14 · "El producto es la idea; la variante es lo que se vende".
// Un gen (Producto: título, técnica, categoría) puede expresarse en una o varias isoformas (Variante: A4 o A3,
// original o lámina). El precio y el stock pertenecen a la variante, porque el A3 cuesta y se agota distinto que el A4.
//
// Regla de migración: la variante POR DEFECTO hereda el id del producto (variante 22 = producto 22).
// Así todo lo que hoy usa un ProductoId (escenas 1–13, inventario, los pedidos 1–200) sigue siendo válido sin traducir nada.

/// <summary>Una fila de la futura tabla Variantes. Lo que entra al carrito.</summary>
/// <remarks>
/// Escena 16: Moneda llegó opcional y al final; todas las variantes de hoy están en la moneda base.
/// Escena 17: VendedorId, con la misma regla; todas las variantes de hoy son de Musa (vendedor #1).
/// Escena 18: PorEjemplar, con la misma regla; todas las variantes de hoy son fungibles (se cuentan con Stock).
/// </remarks>
public sealed record Variante(int VarianteId, int ProductoId, string Sku, string NombreProducto,
                              IReadOnlyDictionary<string, string> Atributos, decimal Precio, int Stock,
                              string Moneda = Dinero.MonedaBase, int VendedorId = Vendedor.MusaId,
                              bool PorEjemplar = false)
{
    public static readonly IReadOnlyDictionary<string, string> SinAtributos = new Dictionary<string, string>();

    /// <summary>La isoforma única: un producto que se vende tal cual, como hasta hoy.</summary>
    public static Variante Unica(Producto p) =>
        new(p.ProductoId, p.ProductoId, p.CodigoProducto, p.NombreProducto, SinAtributos, p.Precio, p.Stock);

    public bool HeredaElId => VarianteId == ProductoId;

    /// <summary>Lo que se guarda en el detalle como foto: si mañana "A3" se llama "Grande", la venta de ayer no cambia.</summary>
    public string Descripcion => Atributos.Count == 0
        ? NombreProducto
        : $"{NombreProducto} ({string.Join(", ", Atributos.Select(a => $"{a.Key}: {a.Value}"))})";
}
