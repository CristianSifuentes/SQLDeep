namespace Musa.Demo.Dominio;

/// <summary>
/// Interfaz = contrato de capacidad, sin estado ni código compartido.
/// Contrato (Liskov): 0 ≤ Calcular(subtotal) ≤ subtotal.
/// </summary>
public interface IReglaDescuento
{
    int TipoClienteId { get; }
    string Descripcion { get; }
    decimal Calcular(decimal subtotal);
}

public sealed class DescuentoRegular : IReglaDescuento
{
    public int TipoClienteId => 1;
    public string Descripcion => "Regular: sin descuento";
    public decimal Calcular(decimal subtotal) => 0m;
}

public sealed class DescuentoPremium : IReglaDescuento
{
    public int TipoClienteId => 2;
    public string Descripcion => "Premium: 5 %";
    public decimal Calcular(decimal subtotal) => Math.Round(subtotal * 0.05m, 2);
}

public sealed class DescuentoCorporativo : IReglaDescuento
{
    public int TipoClienteId => 3;
    public string Descripcion => "Corporativo: 10 % desde $2,000";
    public decimal Calcular(decimal subtotal) => subtotal >= 2000m ? Math.Round(subtotal * 0.10m, 2) : 0m;
}

/// <summary>Abierto/cerrado: VIP llegó después. Fue una clase nueva + una línea en el registro; nada existente cambió.</summary>
public sealed class DescuentoVip : IReglaDescuento
{
    public int TipoClienteId => 4;
    public string Descripcion => "VIP: 12 %";
    public decimal Calcular(decimal subtotal) => Math.Round(subtotal * 0.12m, 2);
}

/// <summary>✗ Viola Liskov: compila, pero rompe el contrato (puede descontar más que el subtotal).</summary>
public sealed class PromoMalHecha : IReglaDescuento
{
    public int TipoClienteId => 4;
    public string Descripcion => "Promo ✗: $500 fijos";
    public decimal Calcular(decimal subtotal) => 500m;
}

/// <summary>Responsabilidad única: solo sabe ELEGIR la regla. Calcular es tarea de cada regla.</summary>
public sealed class CalculadoraDescuentos(IEnumerable<IReglaDescuento> reglas)
{
    private readonly Dictionary<int, IReglaDescuento> _porTipo = reglas.ToDictionary(r => r.TipoClienteId);

    public IReglaDescuento ReglaPara(int tipoClienteId) =>
        _porTipo.TryGetValue(tipoClienteId, out var regla) ? regla : new DescuentoRegular();
}
