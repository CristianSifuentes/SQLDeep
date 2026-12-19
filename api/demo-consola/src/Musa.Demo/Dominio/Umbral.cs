namespace Musa.Demo.Dominio;

/// <summary>
/// Escena 26 · cierra R15. Un monto de NEGOCIO (un umbral o un cargo fijo) dicho en una moneda: «10 % desde 2,000»,
/// «envío base 15», «1 punto cada 100». Antes era un decimal suelto y la moneda era un supuesto; ahora es un dato.
/// Se define POR MONEDA y nunca se traduce solo: 2,000 USD no son 2,000 CLP, ni tampoco «2,000 USD al tipo de cambio
/// de hoy» (ese número lo decide el negocio, redondo y estable, no la fluctuación del día).
/// Caso más simple: solo existe la moneda base, así que todo vale lo mismo que antes.
/// </summary>
public sealed record Umbral
{
    private readonly Dictionary<string, decimal> _porMoneda;

    public string Nombre { get; }
    public IReadOnlyDictionary<string, decimal> PorMoneda => _porMoneda;

    private Umbral(string nombre, Dictionary<string, decimal> porMoneda) => (Nombre, _porMoneda) = (nombre, porMoneda);

    public static Umbral EnBase(string nombre, decimal monto) => new(nombre, new() { [Dinero.MonedaBase] = monto });

    /// <summary>Una moneda más, definida por una persona (el negocio), no calculada. Devuelve un umbral nuevo: es inmutable.</summary>
    public Umbral Con(string moneda, decimal monto) =>
        new(Nombre, new(_porMoneda) { [new Dinero(monto, moneda).Moneda] = monto });

    /// <summary>El valor en la moneda base: lo que el código de siempre usaba como decimal.</summary>
    public decimal Base => _porMoneda[Dinero.MonedaBase];

    /// <summary>Sin valor para esa moneda, falla con nombre y apellido: nunca compara 2,000 CLP contra un umbral pensado en USD.</summary>
    public Resultado<Dinero> En(string moneda) => _porMoneda.TryGetValue(moneda, out var monto)
        ? Resultado<Dinero>.Ok(new Dinero(monto, moneda))
        : Resultado<Dinero>.Falla($"«{Nombre}» no está definido en {moneda}: un umbral se define por moneda, no se convierte solo.");

    public override string ToString() => string.Join(" · ", _porMoneda.Select(p => new Dinero(p.Value, p.Key).ToString()));
}
