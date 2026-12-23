using System.Globalization;
using Microsoft.Data.SqlClient;

namespace Musa.Consultas.Tests;

/// <summary>Las pruebas leen la base Musa real. Sin MUSA_CONN se SALTAN (no fallan): no todos tienen el contenedor.</summary>
internal static class BaseMusa
{
    public static string? Cadena => Environment.GetEnvironmentVariable("MUSA_CONN");
    public const string SinBase = "Define MUSA_CONN con la cadena de la base Musa (docker compose up) para correr esta prueba.";

    /// <summary>Corre el T-SQL oficial con ADO.NET puro y devuelve cada fila como texto normalizado.</summary>
    public static async Task<List<string>> FilasDeTsqlAsync(string tsql)
    {
        await using var conexion = new SqlConnection(Cadena);
        await conexion.OpenAsync();
        await using var comando = new SqlCommand(tsql, conexion);
        await using var lector = await comando.ExecuteReaderAsync();
        var filas = new List<string>();
        while (await lector.ReadAsync())
            filas.Add(string.Join(" | ", Enumerable.Range(0, lector.FieldCount).Select(i =>
                // ADO.NET entrega una columna DATE como DateTime a medianoche; EF la entrega como DateOnly.
                lector.GetDataTypeName(i) == "date" && !lector.IsDBNull(i)
                    ? Texto(DateOnly.FromDateTime(lector.GetDateTime(i)))
                    : Texto(lector.GetValue(i)))));
        return filas;
    }

    /// <summary>Cada fila de LINQ (un record posicional) como texto, en el orden de sus propiedades.</summary>
    public static List<string> FilasDeLinq(IEnumerable<object> filas) =>
        [.. filas.Select(f => string.Join(" | ", Valores(f).Select(Texto)))];

    // Un record: sus propiedades en orden. Una fila DINÁMICA (PIVOT con columnas que salen de los datos): sus valores.
    private static IEnumerable<object?> Valores(object fila) => fila switch
    {
        IEnumerable<KeyValuePair<string, object?>> columnas => columnas.Select(c => c.Value),
        _ => fila.GetType().GetProperties().Where(p => p.Name != "EqualityContract").Select(p => p.GetValue(fila)),
    };

    // SQL y C# no representan igual los mismos valores: DATE llega como DateTime en ADO.NET y como DateOnly en EF;
    // 236.610000 y 236.61 son el mismo número. Se compara el VALOR, no la representación.
    private static string Texto(object? valor) => valor switch
    {
        null or DBNull => "NULL",
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        decimal m => m.ToString("0.############", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => valor.ToString() ?? "",
    };
}

/// <summary>Un [Fact] que se salta solo cuando no hay base.</summary>
public sealed class FactConMusaAttribute : FactAttribute
{
    public FactConMusaAttribute() { if (BaseMusa.Cadena is null) Skip = BaseMusa.SinBase; }
}

/// <summary>Un [Theory] que se salta solo cuando no hay base.</summary>
public sealed class TheoryConMusaAttribute : TheoryAttribute
{
    public TheoryConMusaAttribute() { if (BaseMusa.Cadena is null) Skip = BaseMusa.SinBase; }
}
