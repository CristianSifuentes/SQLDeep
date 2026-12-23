namespace Musa.Consultas.Application.Ventanas;

/// <summary>
/// Las funciones de ventana de SQL Server (OVER) como operadores de LINQ to Objects.
///
/// EF Core no traduce ROW_NUMBER, RANK, LAG, NTILE ni PERCENTILE_CONT escritos a mano. La estrategia HÍBRIDA reparte el
/// trabajo: SQL agrupa y devuelve pocas filas (12 meses, 39 productos, 85 clientes) y estos operadores calculan la ventana
/// en memoria, en una sola pasada y casi todos en streaming (yield return: entregan cada fila apenas la tienen).
///
/// Convención: como en SQL, PARTITION BY es un GroupBy y ORDER BY es el orden de entrada. Cada operador recibe las filas
/// YA ORDENADAS de una partición: «filas.GroupBy(p).SelectMany(g => g.OrderBy(o).ConRank(o))».
/// </summary>
public static class Ventana
{
    /// <summary>ROW_NUMBER(): 1, 2, 3… aunque haya empates (con empates, el ganador es arbitrario: hay que desempatar).</summary>
    public static IEnumerable<(T Fila, int Numero)> ConNumeroDeFila<T>(this IEnumerable<T> ordenadas)
    {
        var n = 0;
        foreach (var fila in ordenadas) yield return (fila, ++n);
    }

    /// <summary>RANK(): los empatados comparten puesto y el siguiente SALTA (10, 10, 8 → 1, 1, 3).</summary>
    public static IEnumerable<(T Fila, int Puesto)> ConRank<T, TClave>(this IEnumerable<T> ordenadas, Func<T, TClave> clave) =>
        Rankear(ordenadas, clave, denso: false);

    /// <summary>DENSE_RANK(): los empatados comparten puesto y el siguiente NO salta (10, 10, 8 → 1, 1, 2).</summary>
    public static IEnumerable<(T Fila, int Puesto)> ConDenseRank<T, TClave>(this IEnumerable<T> ordenadas, Func<T, TClave> clave) =>
        Rankear(ordenadas, clave, denso: true);

    private static IEnumerable<(T Fila, int Puesto)> Rankear<T, TClave>(IEnumerable<T> ordenadas, Func<T, TClave> clave, bool denso)
    {
        var comparador = EqualityComparer<TClave>.Default;
        int fila = 0, puesto = 0;
        TClave? anterior = default;
        foreach (var actual in ordenadas)
        {
            fila++;
            var k = clave(actual);
            if (fila == 1 || !comparador.Equals(k, anterior))
                puesto = denso ? puesto + 1 : fila;     // la única diferencia entre RANK y DENSE_RANK
            anterior = k;
            yield return (actual, puesto);
        }
    }

    /// <summary>
    /// NTILE(n): reparte las filas en n grupos lo más parejos posible; si no es exacto, los PRIMEROS grupos tienen una fila
    /// más. Es el único operador que necesita saber cuántas filas hay ANTES de empezar: por eso pide una lista, no un IEnumerable.
    /// </summary>
    public static IEnumerable<(T Fila, int Grupo)> ConNtile<T>(this IReadOnlyList<T> ordenadas, int grupos)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(grupos, 1);
        var tamano = ordenadas.Count / grupos;
        var conUnaMas = ordenadas.Count % grupos;       // los primeros «conUnaMas» grupos llevan tamano + 1 filas
        var i = 0;
        for (var g = 1; g <= grupos && i < ordenadas.Count; g++)
            for (var k = 0; k < tamano + (g <= conUnaMas ? 1 : 0); k++)
                yield return (ordenadas[i++], g);
    }

    /// <summary>LAG(col): el valor de la fila ANTERIOR (default en la primera). Streaming: recuerda una sola fila.</summary>
    public static IEnumerable<(T Actual, T? Anterior)> ConAnterior<T>(this IEnumerable<T> ordenadas)
    {
        T? anterior = default;
        foreach (var actual in ordenadas)
        {
            yield return (actual, anterior);
            anterior = actual;
        }
    }

    /// <summary>
    /// LEAD(col): el valor de la fila SIGUIENTE (default en la última). Para entregar una fila hay que haber LEÍDO la que
    /// sigue: el iterador va siempre un paso adelantado. Es streaming con un búfer de una fila.
    /// </summary>
    public static IEnumerable<(T Actual, T? Siguiente)> ConSiguiente<T>(this IEnumerable<T> ordenadas)
    {
        using var e = ordenadas.GetEnumerator();
        if (!e.MoveNext()) yield break;
        var actual = e.Current;
        while (e.MoveNext())
        {
            yield return (actual, e.Current);
            actual = e.Current;
        }
        yield return (actual, default);
    }

    /// <summary>SUM(x) OVER (ORDER BY … ROWS UNBOUNDED PRECEDING): el total acumulado.</summary>
    public static IEnumerable<(T Fila, decimal Acumulado)> ConAcumulado<T>(this IEnumerable<T> ordenadas, Func<T, decimal> valor)
    {
        var acumulado = 0m;
        foreach (var fila in ordenadas)
        {
            acumulado += valor(fila);
            yield return (fila, acumulado);
        }
    }

    /// <summary>
    /// AVG(x) OVER (ORDER BY … ROWS BETWEEN n-1 PRECEDING AND CURRENT ROW): el promedio móvil de n filas.
    /// Un búfer CIRCULAR de tamaño fijo: suma el que entra y resta el que sale, en O(1) por fila y sin listas que crezcan.
    /// </summary>
    public static IEnumerable<(T Fila, decimal Promedio)> ConPromedioMovil<T>(this IEnumerable<T> ordenadas, Func<T, decimal> valor, int filas)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(filas, 1);
        var anillo = new decimal[filas];
        var (suma, vistos) = (0m, 0);
        foreach (var fila in ordenadas)
        {
            var v = valor(fila);
            var posicion = vistos % filas;
            if (vistos >= filas) suma -= anillo[posicion];   // sale el más viejo de la ventana
            anillo[posicion] = v;
            suma += v;
            vistos++;
            yield return (fila, ComoSql.PromedioDe(suma, Math.Min(vistos, filas)));
        }
    }

    /// <summary>
    /// PERCENTILE_CONT(p) WITHIN GROUP (ORDER BY x): interpola entre los dos valores vecinos. La mediana es p = 0.5.
    /// Devuelve double (FLOAT en SQL Server): por eso la mediana oficial sale como 2741.9850000000001.
    /// </summary>
    public static double PercentilContinuo(this IEnumerable<decimal> valores, double p)
    {
        var ordenados = valores.Select(v => (double)v).Order().ToArray();
        if (ordenados.Length == 0) throw new InvalidOperationException("PERCENTILE_CONT de un conjunto vacío.");
        var posicion = p * (ordenados.Length - 1);
        var abajo = (int)Math.Floor(posicion);
        var arriba = (int)Math.Ceiling(posicion);
        return ordenados[abajo] + (posicion - abajo) * (ordenados[arriba] - ordenados[abajo]);
    }

    /// <summary>STDEV(x): desviación estándar MUESTRAL (divide entre n − 1). Con una sola fila, SQL devuelve NULL.</summary>
    public static double? DesviacionMuestral(this IReadOnlyCollection<decimal> valores)
    {
        if (valores.Count < 2) return null;
        var media = valores.Average(v => (double)v);
        var suma = valores.Sum(v => Math.Pow((double)v - media, 2));
        return Math.Sqrt(suma / (valores.Count - 1));
    }
}
