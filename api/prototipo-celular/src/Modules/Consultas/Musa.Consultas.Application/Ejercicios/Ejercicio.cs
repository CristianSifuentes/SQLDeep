namespace Musa.Consultas.Application.Ejercicios;

/// <summary>
/// Un ejercicio de sqlserver/ traducido a LINQ: su T-SQL oficial (ejercicios/respuestas_tsql_musa.pdf),
/// la consulta LINQ que lo reemplaza y el concepto de LINQ que enseña.
/// </summary>
/// <param name="Consulta">
/// Una FUNCIÓN que arma la consulta, no la consulta ya ejecutada: devolver IQueryable es ejecución diferida.
/// IQueryable&lt;object&gt; funciona porque IQueryable&lt;out T&gt; es covariante y todos los resultados son records (clases).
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
    Func<IMusaLectura, IQueryable<object>> Consulta,
    bool EmpatesEnElOrden = false);
