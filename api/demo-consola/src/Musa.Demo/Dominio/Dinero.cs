using System.Globalization;

namespace Musa.Demo.Dominio;

/// <summary>
/// Escena 16 · cierra R7: un monto sin moneda es media verdad. "100" no significa nada; "100 USD" y "100 CLP" sí,
/// y valen unas mil veces distinto. Dinero no deja sumar monedas distintas: eso exige un tipo de cambio,
/// que es un dato externo (DC15) y una foto de la venta (DC17), no una suma.
///
/// Mezclar monedas es un ERROR DE PROGRAMACIÓN (lanza), no una regla de negocio. Las reglas de negocio
/// (un pedido en CLP no acepta una variante en USD) las decide la membrana del Pedido con Resultado.
/// </summary>
public sealed record Dinero
{
    /// <summary>Supuesto provisional (pregunta G6): los CSV de Musa no dicen en qué moneda están sus precios.</summary>
    public const string MonedaBase = "USD";

    public decimal Monto { get; }
    public string Moneda { get; }

    public Dinero(decimal monto, string moneda)
    {
        if (moneda is not { Length: 3 } || !moneda.All(char.IsAsciiLetterUpper))
            throw new ArgumentException($"«{moneda}» no es un código ISO 4217 (tres letras mayúsculas).", nameof(moneda));
        Monto = monto;
        Moneda = moneda;
    }

    public static Dinero EnBase(decimal monto) => new(monto, MonedaBase);
    public static Dinero Cero(string moneda) => new(0m, moneda);

    public static Dinero operator +(Dinero a, Dinero b) => new(a.Monto + b.Monto, Comun(a, b));
    public static Dinero operator -(Dinero a, Dinero b) => new(a.Monto - b.Monto, Comun(a, b));
    public static Dinero operator *(Dinero a, decimal factor) => new(a.Monto * factor, a.Moneda);

    private static string Comun(Dinero a, Dinero b) => a.Moneda == b.Moneda
        ? a.Moneda
        : throw new InvalidOperationException($"No se suman {a.Moneda} y {b.Moneda} sin un tipo de cambio.");

    public override string ToString() => $"{Monto.ToString("#,##0.00", CultureInfo.InvariantCulture)} {Moneda}";
}
