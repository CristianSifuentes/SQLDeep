using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application.Ejercicios;
using Musa.Consultas.Infrastructure;

namespace Musa.Consultas.Tests;

/// <summary>
/// La función de aptitud de la célula: cada consulta LINQ devuelve EXACTAMENTE lo mismo que su T-SQL oficial,
/// corridas las dos contra la misma base. Si alguien «optimiza» un LINQ y cambia el resultado, esta prueba lo dice.
/// </summary>
public sealed class EjerciciosTests
{
    public static TheoryData<int> Numeros() => [.. Biblioteca.Todos.Select(e => e.Numero)];
    public static TheoryData<int> Traducidas() => [.. Biblioteca.Todos.Where(e => e.Estrategia == Estrategia.Traducida).Select(e => e.Numero)];

    [TheoryConMusa]
    [MemberData(nameof(Numeros))]
    public async Task El_LINQ_devuelve_lo_mismo_que_el_TSQL_oficial(int numero)
    {
        var ejercicio = Biblioteca.Buscar(numero)!;
        using var db = (DbContext)ConsultasModule.Crear(BaseMusa.Cadena!);

        var linq = BaseMusa.FilasDeLinq(await ejercicio.EjecutarAsync((Application.IMusaLectura)db));
        var tsql = await BaseMusa.FilasDeTsqlAsync(ejercicio.TsqlOficial);

        Assert.NotEmpty(tsql);
        if (ejercicio.EmpatesEnElOrden)
            Assert.Equal(tsql.Order(StringComparer.Ordinal), linq.Order(StringComparer.Ordinal)); // mismo conjunto de filas
        else
            Assert.Equal(tsql, linq);                                                          // mismas filas, mismo orden
    }

    [TheoryConMusa]
    [MemberData(nameof(Traducidas))]
    public void Cada_consulta_se_traduce_a_SQL_sin_evaluar_nada_en_memoria(int numero)
    {
        // ToQueryString no toca la base: solo traduce el árbol de expresión. Si una parte no se pudiera traducir,
        // EF lanzaría aquí (y no a mitad de una petición en producción).
        var ejercicio = Biblioteca.Buscar(numero)!;
        using var db = (DbContext)ConsultasModule.Crear(BaseMusa.Cadena!);
        var sql = ejercicio.Consulta!((Application.IMusaLectura)db).ToQueryString();
        // Las consultas con valores capturados empiezan con DECLARE @… (los parámetros) y una línea en blanco.
        var primeraSentencia = sql.Split('\n').Select(l => l.Trim()).First(l => l.Length > 0 && !l.StartsWith("DECLARE", StringComparison.Ordinal)
                                                                                      && !l.StartsWith("--", StringComparison.Ordinal)); // TagWith
        Assert.StartsWith("SELECT", primeraSentencia);
    }
}
