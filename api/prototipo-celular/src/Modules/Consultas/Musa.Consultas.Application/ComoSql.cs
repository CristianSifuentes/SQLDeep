namespace Musa.Consultas.Application;

/// <summary>
/// Funciones que EF NO traduce solo, declaradas en el PUERTO y traducidas en el ADAPTADOR.
/// Application no puede usar EF.Functions.DateDiffDay: vive en el paquete de SQL Server, y Application no sabe qué base hay.
/// Así que declara la función con un cuerpo que lanza, e Infrastructure le dice a EF cómo escribirla en SQL
/// (HasDbFunction + HasTranslation en MusaDbContext). Dentro de un IQueryable nunca se ejecuta: EF lee su NOMBRE en el árbol.
/// </summary>
public static class FuncionesSql
{
    /// <summary>DATEDIFF(DAY, desde, hasta): cuenta los cambios de día (medianoches), no las 24 h transcurridas.</summary>
    public static int DiasEntre(DateOnly desde, DateTime hasta) =>
        throw new NotSupportedException("FuncionesSql.DiasEntre solo existe dentro de una consulta de EF (se traduce a DATEDIFF).");

    /// <summary>DATEDIFF(DAY, desde, hasta) entre dos fechas con hora.</summary>
    public static int DiasEntre(DateTime desde, DateTime hasta) =>
        throw new NotSupportedException("FuncionesSql.DiasEntre solo existe dentro de una consulta de EF (se traduce a DATEDIFF).");
}

/// <summary>
/// La semántica de SQL Server escrita en C#, para la parte HÍBRIDA (lo que corre en memoria). Si C# redondea o cuenta
/// distinto que SQL, el mismo cálculo da otro número: las pruebas lo detectarían.
/// </summary>
public static class ComoSql
{
    /// <summary>
    /// CAST(x AS DECIMAL(p, d)) redondea «la mitad hacia afuera» (2.345 → 2.35). Math.Round, por defecto, redondea
    /// «al par» (2.345 → 2.34: el redondeo del banquero). Hay que pedirlo explícitamente.
    /// </summary>
    public static decimal Redondear(decimal valor, int decimales) => Math.Round(valor, decimales, MidpointRounding.AwayFromZero);

    /// <summary>AVG sobre DECIMAL: SQL Server calcula con 6 decimales (DECIMAL(38, 6)) antes de cualquier CAST.</summary>
    public static decimal Promedio(IEnumerable<decimal> valores)
    {
        var (suma, cuantos) = valores.Aggregate((Suma: 0m, Cuantos: 0), (a, v) => (a.Suma + v, a.Cuantos + 1));
        return PromedioDe(suma, cuantos);
    }

    /// <summary>El AVG de SQL Server a partir de la suma y la cantidad (6 decimales, como DECIMAL(38, 6)).</summary>
    public static decimal PromedioDe(decimal suma, int cuantos) => cuantos == 0 ? 0 : Math.Round(suma / cuantos, 6, MidpointRounding.ToZero);

    /// <summary>AVG sobre INT devuelve INT: trunca hacia cero (AVG de 1 y 2 es 1, no 1.5).</summary>
    public static int PromedioEntero(IReadOnlyCollection<int> valores) => valores.Count == 0 ? 0 : (int)(valores.Sum(v => (long)v) / valores.Count);

    /// <summary>DATEDIFF(DAY, a, b): las medianoches entre las dos fechas (la hora no cuenta).</summary>
    public static int DiasEntre(DateTime a, DateTime b) => b.Date.Subtract(a.Date).Days;

    /// <summary>DATEDIFF(MONTH, a, b): los cambios de mes. Del 31-ene al 1-feb es 1, aunque pasó un día.</summary>
    public static int MesesEntre(DateOnly a, DateOnly b) => (b.Year - a.Year) * 12 + b.Month - a.Month;

    /// <summary>DATEPART(QUARTER, f).</summary>
    public static int Trimestre(DateTime f) => (f.Month - 1) / 3 + 1;

    /// <summary>DATEDIFF(QUARTER, a, b).</summary>
    public static int TrimestresEntre(DateTime a, DateTime b) => (b.Year - a.Year) * 4 + Trimestre(b) - Trimestre(a);

    /// <summary>DATEFROMPARTS(YEAR(f), MONTH(f), 1).</summary>
    public static DateOnly InicioDeMes(DateTime f) => new(f.Year, f.Month, 1);

    /// <summary>
    /// 100.0 * a / NULLIF(b, 0) con CAST a DECIMAL(…, d). NULLIF convierte el divisor 0 en NULL, y dividir entre NULL da NULL:
    /// en C#, un decimal? que es null.
    /// </summary>
    public static decimal? Porcentaje(decimal parte, decimal? total, int decimales = 2) =>
        total is null or 0 ? null : Redondear(100m * parte / total.Value, decimales);
}
