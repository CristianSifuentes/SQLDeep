using Microsoft.EntityFrameworkCore;

namespace Musa.Consultas.Application.Ejercicios;

/// <summary>
/// Dónde se resuelve cada ejercicio. Es la pregunta de diseño más importante de una lectura:
/// ¿qué parte hace la base y qué parte hace C#?
/// </summary>
public enum Estrategia
{
    /// <summary>Todo el LINQ se traduce a UN SELECT. La base hace todo y llegan solo las filas del resultado.</summary>
    Traducida,
    /// <summary>
    /// SQL hace el trabajo pesado (filtrar, unir, agrupar) y devuelve POCAS filas. C# termina con lo que EF no traduce
    /// (funciones de ventana, percentiles, calendarios). Es como una célula: la membrana deja entrar poco y el interior procesa.
    /// </summary>
    Hibrida,
    /// <summary>SQL escrito a mano y parametrizado (SqlQuery + FormattableString): cuando SQL expresa la idea mejor que LINQ.</summary>
    Nativa,
}

/// <summary>
/// Un ejercicio de sqlserver/ traducido a C#: su T-SQL oficial (ejercicios/respuestas_tsql_musa.pdf),
/// el código que lo reemplaza y el concepto que enseña.
/// </summary>
/// <param name="Consulta">
/// Para la estrategia Traducida: una FUNCIÓN que arma la consulta, no la consulta ya ejecutada. Devolver IQueryable es
/// ejecución diferida. IQueryable&lt;object&gt; funciona porque IQueryable&lt;out T&gt; es covariante y todos los
/// resultados son records (clases). Es null en las estrategias Híbrida y Nativa, que usan <see cref="Materializar"/>.
/// </param>
/// <param name="EmpatesEnElOrden">
/// true si el ORDER BY oficial deja filas empatadas (mismo precio, mismo stock…): SQL Server puede devolver los empates
/// en cualquier orden, así que la prueba compara el conjunto y no la posición.
/// </param>
public sealed record Ejercicio(
    int Numero,
    string Nivel,
    string Titulo,
    string ConceptosSql,
    string ConceptoLinq,
    string TsqlOficial,
    Func<IMusaLectura, IQueryable<object>>? Consulta,
    bool EmpatesEnElOrden = false)
{
    /// <summary>Para las estrategias Híbrida y Nativa: trae los datos y termina el cálculo. Devuelve las filas ya en memoria.</summary>
    public Func<IMusaLectura, CancellationToken, Task<IReadOnlyList<object>>>? Materializar { get; init; }

    public Estrategia Estrategia { get; init; } = Estrategia.Traducida;

    /// <summary>
    /// true si el T-SQL oficial crea objetos en la base (vista, función, procedimiento). <see cref="TsqlOficial"/> guarda
    /// entonces su EQUIVALENTE en un solo SELECT (la vista o la función «en línea»), para poder compararlo sin modificar la base.
    /// </summary>
    public bool OficialEnLinea { get; init; }

    /// <summary>Corre el ejercicio con la estrategia que le toca. Un solo punto de entrada para la API y las pruebas.</summary>
    public async Task<IReadOnlyList<object>> EjecutarAsync(IMusaLectura db, CancellationToken ct = default) =>
        Consulta is { } consulta
            ? await consulta(db).ToListAsync(ct)
            : await Materializar!(db, ct);
}

/// <summary>Fábricas cortas para declarar los catálogos de cada nivel sin repetir el nombre del nivel 20 veces.</summary>
internal static class Catalogar
{
    public static Ejercicio Traducida(string nivel, int numero, string titulo, string sql, string linq, string tsql,
                                      Func<IMusaLectura, IQueryable<object>> consulta, bool empates = false, bool enLinea = false) =>
        new(numero, nivel, titulo, sql, linq, tsql, consulta, empates) { OficialEnLinea = enLinea };

    /// <summary>
    /// Task&lt;IReadOnlyList&lt;T&gt;&gt; NO es covariante (Task es una clase, y solo las interfaces y los delegados admiten out),
    /// así que no se convierte solo en Task&lt;IReadOnlyList&lt;object&gt;&gt;. La lambda await-ea y deja que la covarianza de
    /// IReadOnlyList&lt;out T&gt; haga la conversión: sin copiar la lista.
    /// </summary>
    public static Ejercicio Hibrida<T>(string nivel, int numero, string titulo, string sql, string linq, string tsql,
                                       Func<IMusaLectura, CancellationToken, Task<IReadOnlyList<T>>> materializar,
                                       bool empates = false, bool enLinea = false, Estrategia estrategia = Estrategia.Hibrida) where T : class =>
        new(numero, nivel, titulo, sql, linq, tsql, null, empates)
        {
            Materializar = async (db, ct) => await materializar(db, ct),
            Estrategia = estrategia,
            OficialEnLinea = enLinea,
        };
}
