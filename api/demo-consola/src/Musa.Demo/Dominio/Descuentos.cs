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

    /// <summary>
    /// Escena 26 · R15. Un PORCENTAJE no tiene moneda: el 5 % de 64,000 CLP es 3,200 CLP. Por eso, por defecto, el monto sale
    /// en la moneda del subtotal. Una regla con un umbral o un monto fijo SÍ tiene moneda y redefine este método.
    /// </summary>
    Resultado<Dinero> Calcular(Dinero subtotal) => Resultado<Dinero>.Ok(new Dinero(Calcular(subtotal.Monto), subtotal.Moneda));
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
    /// <summary>R15: el «2,000» era USD sin decirlo. Ahora lo dice, y otra moneda se agrega con <see cref="Umbral.Con"/>.</summary>
    public static readonly Umbral DesdeBase = Umbral.EnBase("Corporativo: 10 % desde", 2000m);
    private readonly Umbral _desde;

    // El constructor público no cambió (lo que ve DI y la escena 10); el umbral en otras monedas entra por la fábrica.
    public DescuentoCorporativo() : this(DesdeBase) { }
    private DescuentoCorporativo(Umbral desde) => _desde = desde;
    public static DescuentoCorporativo ConUmbral(Umbral desde) => new(desde);

    public int TipoClienteId => 3;
    public string Descripcion => "Corporativo: 10 % desde $2,000";

    /// <summary>Lo de siempre: un subtotal en la moneda base.</summary>
    public decimal Calcular(decimal subtotal) => subtotal >= _desde.Base ? Math.Round(subtotal * 0.10m, 2) : 0m;

    public Resultado<Dinero> Calcular(Dinero subtotal)
    {
        var desde = _desde.En(subtotal.Moneda);
        if (!desde.Exito) return Resultado<Dinero>.Falla(desde.Error!);
        var monto = subtotal.Monto >= desde.Valor!.Monto ? Math.Round(subtotal.Monto * 0.10m, 2) : 0m;
        return Resultado<Dinero>.Ok(new Dinero(monto, subtotal.Moneda));
    }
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
