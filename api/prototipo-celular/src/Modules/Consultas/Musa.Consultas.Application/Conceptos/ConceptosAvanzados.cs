using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application.Modelo;

namespace Musa.Consultas.Application.Conceptos;

// LINQ avanzado sobre las 9 tablas de Musa, en cinco bloques. Cada método tiene su prueba en
// tests/Musa.Consultas.Tests/ConceptosTests.cs: la prueba ES la demostración (corre, mide y compara).

// ═══════════════ 1 · Ejecución diferida vs. inmediata, y streaming ═══════════════
public static class Ejecucion
{
    /// <summary>
    /// DIFERIDA: la consulta captura la VARIABLE minimo (no su valor). Si cambia antes de ejecutar, la consulta
    /// usa el valor nuevo. Es útil para componer, y peligroso si la variable cambia sin que te des cuenta.
    /// </summary>
    public static (IQueryable<Producto> Consulta, Action<decimal> CambiarMinimo) ProductosDesde(IMusaLectura db, decimal minimoInicial)
    {
        var minimo = minimoInicial;
        var consulta = db.Productos.Where(p => p.Precio >= minimo);   // nada se ejecuta todavía
        return (consulta, nuevo => minimo = nuevo);
    }

    /// <summary>
    /// STREAMING vs. NO STREAMING, en memoria: Where y Select entregan cada elemento apenas lo procesan; OrderBy
    /// necesita LEER TODO antes de entregar el primero. El registro de eventos lo deja a la vista.
    /// </summary>
    public static List<string> OrdenDeEjecucion(IEnumerable<int> numeros, bool ordenar)
    {
        var eventos = new List<string>();
        var leidos = numeros.Select(n => { eventos.Add($"leo {n}"); return n; });
        var consulta = ordenar ? leidos.OrderBy(n => n) : leidos.Where(_ => true);
        foreach (var n in consulta.Take(2))
            eventos.Add($"entrego {n}");
        return eventos;
    }
}

// ═══════════════ 2 · IEnumerable vs. IQueryable y árboles de expresión ═══════════════
public sealed record PrecioDeProducto(string NombreProducto, decimal Precio);

public static class Proveedores
{
    /// <summary>✓ IQueryable: el Where viaja a SQL (WHERE [p].[Precio] > 500). La base filtra; llegan 5 filas.</summary>
    public static IQueryable<Producto> CarosEnSql(IMusaLectura db) => db.Productos.Where(p => p.Precio > 500);

    /// <summary>
    /// ✗ La trampa: AsEnumerable() CORTA la traducción. Todo lo que sigue corre en memoria: SQL trae los 39 productos
    /// (SELECT sin WHERE) y C# filtra. Con millones de filas, es un escaneo completo y mucha memoria.
    /// </summary>
    public static IEnumerable<Producto> CarosEnMemoria(IMusaLectura db) => db.Productos.AsEnumerable().Where(p => p.Precio > 500);

    // Un método C# común: EF no sabe traducirlo a SQL.
    public static bool EsCaro(Producto p) => p.Precio > 500;

    /// <summary>✗ Un método propio dentro de un IQueryable: EF no puede traducirlo y LANZA al ejecutar (no en silencio).</summary>
    public static IQueryable<Producto> CarosConMetodoPropio(IMusaLectura db) => db.Productos.Where(p => EsCaro(p));

    /// <summary>
    /// ✗ Ordenar por un miembro de un record creado con CONSTRUCTOR: EF no puede «ver» qué argumento es Precio y no
    /// traduce. ✓ Ordenar antes de proyectar, o proyectar a un tipo anónimo o con inicializador ({ Precio = … }).
    /// </summary>
    public static IQueryable<PrecioDeProducto> OrdenadoPorRecord(IMusaLectura db) =>
        db.Productos.Select(p => new PrecioDeProducto(p.NombreProducto, p.Precio)).OrderBy(x => x.Precio);

    public static IQueryable<PrecioDeProducto> OrdenadoAntesDeProyectar(IMusaLectura db) =>
        db.Productos.OrderBy(p => p.Precio).Select(p => new PrecioDeProducto(p.NombreProducto, p.Precio));

    /// <summary>
    /// ✓ La forma de reutilizar una regla sin perder la traducción: una Expression (un árbol), no un Func (un delegado).
    /// Expression&lt;Func&lt;Producto, bool&gt;&gt; es DATO que EF lee; Func&lt;Producto, bool&gt; es CÓDIGO compilado que EF no puede leer.
    /// </summary>
    public static readonly Expression<Func<Producto, bool>> Caro = p => p.Precio > 500;
}

// ═══════════════ 3 · Composición avanzada y operadores clave ═══════════════
public sealed record PaisConSucursales(string NombrePais, int Sucursales);
public sealed record ProductoVendido(string NombreProducto, int Unidades);
public sealed record ResumenPedido(int Lineas, int Unidades, decimal Total, string ProductoMasCaro);

public static class Composicion
{
    /// <summary>
    /// LEFT JOIN con GroupJoin + SelectMany + DefaultIfEmpty (la sintaxis de consulta lo escribe con «into»).
    /// Los países SIN sucursales aparecen con 0, que un join común descartaría.
    /// </summary>
    public static IQueryable<PaisConSucursales> PaisesConSucursales(IMusaLectura db) =>
        from p in db.Paises
        join s in db.Sucursales on p.PaisId equals s.PaisId into suyas       // GroupJoin
        from s in suyas.DefaultIfEmpty()                                     // LEFT: si no hay, una fila con null
        // (int?) porque del lado derecho de un LEFT JOIN puede no haber fila: el id llega como NULL.
        group (int?)s.SucursalId by p.NombrePais into g
        orderby g.Count(id => id != null) descending, g.Key
        select new PaisConSucursales(g.Key, g.Count(id => id != null));      // COUNT(columna) ignora los NULL

    /// <summary>SelectMany aplana pedidos → líneas: «todas las líneas de todos los pedidos completados».</summary>
    public static IQueryable<ProductoVendido> MasVendidos(IMusaLectura db, int cuantos) =>
        db.Pedidos.Where(p => p.Estado == "Completado")
                  .SelectMany(p => p.Detalles)                                // de N pedidos a M líneas
                  .GroupBy(d => d.Producto.NombreProducto)
                  // Un tipo ANÓNIMO para ordenar: EF ve sus miembros. Si se ordenara por x.Unidades de un record creado
                  // con constructor (new ProductoVendido(…)), EF no sabría qué argumento es Unidades y no traduce.
                  .Select(g => new { Nombre = g.Key, Unidades = g.Sum(d => d.Cantidad) })
                  .OrderByDescending(x => x.Unidades).ThenBy(x => x.Nombre)
                  .Take(cuantos)
                  .Select(x => new ProductoVendido(x.Nombre, x.Unidades));   // el record, al final

    /// <summary>
    /// Aggregate con SEMILLA y SELECTOR DE RESULTADO: varios acumulados en UNA pasada, que Sum/Max no dan juntos.
    /// Corre en memoria (Aggregate no se traduce a SQL): primero se trae la poca data necesaria.
    /// </summary>
    public static ResumenPedido Resumir(IEnumerable<(string Producto, int Cantidad, decimal PrecioUnitario)> lineas) =>
        lineas.Aggregate(
            seed: (Lineas: 0, Unidades: 0, Total: 0m, MasCaro: (Nombre: "", Precio: -1m)),
            func: (acc, l) => (acc.Lineas + 1, acc.Unidades + l.Cantidad, acc.Total + l.Cantidad * l.PrecioUnitario,
                               l.PrecioUnitario > acc.MasCaro.Precio ? (l.Producto, l.PrecioUnitario) : acc.MasCaro),
            resultSelector: acc => new ResumenPedido(acc.Lineas, acc.Unidades, acc.Total, acc.MasCaro.Nombre));

    /// <summary>Chunk: lotes de tamaño fijo (por ejemplo, para mandar correos de a 25). El último puede ser más chico.</summary>
    public static IEnumerable<string[]> EnLotes(IEnumerable<string> emails, int tamano) => emails.Chunk(tamano);

    /// <summary>DistinctBy, MaxBy, MinBy (.NET 6+): el elemento entero, no solo la clave o el valor.</summary>
    public static (Cliente UnoPorCiudad, Producto MasCaro, Producto MasBarato) Extremos(IReadOnlyList<Cliente> clientes, IReadOnlyList<Producto> productos) =>
        (clientes.DistinctBy(c => c.Ciudad).First(), productos.MaxBy(p => p.Precio)!, productos.MinBy(p => p.Precio)!);
}

/// <summary>
/// IEqualityComparer propio: dos ciudades son la misma aunque cambien mayúsculas, tildes o espacios
/// («Bogotá», «bogota », «BOGOTÁ»). Equals y GetHashCode deben normalizar IGUAL, o el Distinct falla en silencio.
/// </summary>
public sealed class CiudadNormalizada : IEqualityComparer<string>
{
    public static readonly CiudadNormalizada Instancia = new();

    public bool Equals(string? a, string? b) => Normalizar(a) == Normalizar(b);
    public int GetHashCode(string ciudad) => Normalizar(ciudad).GetHashCode(StringComparison.Ordinal);

    private static string Normalizar(string? texto)
    {
        var descompuesto = (texto ?? "").Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        // FormD separa «á» en «a» + tilde; se descartan las marcas diacríticas.
        return new string([.. descompuesto.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)]);
    }
}

// ═══════════════ 4 · Consultas dinámicas ═══════════════
/// <summary>Los criterios OPCIONALES de una búsqueda: null = «no filtrar por esto».</summary>
public sealed record FiltroProductos(string? Texto = null, int? CategoriaId = null, decimal? PrecioMinimo = null,
                                     decimal? PrecioMaximo = null, bool SoloConStock = false, int Pagina = 1, int Tamano = 10);

public sealed record ProductoEnLista(int ProductoId, string CodigoProducto, string NombreProducto, string Categoria, decimal Precio, int Stock);
public sealed record Pagina<T>(IReadOnlyList<T> Filas, int Total, int NumeroPagina, int Tamano)
{
    public int Paginas => (Total + Tamano - 1) / Tamano;
}

public static class Dinamicas
{
    /// <summary>
    /// Encadenar IQueryable con condicionales: UNA consulta que agrega solo los filtros que llegaron.
    /// La alternativa (un if por combinación, o «WHERE @x IS NULL OR …») duplica código o confunde al optimizador.
    /// </summary>
    public static IQueryable<Producto> Aplicar(IQueryable<Producto> productos, FiltroProductos f)
    {
        if (!string.IsNullOrWhiteSpace(f.Texto)) productos = productos.Where(p => p.NombreProducto.Contains(f.Texto));
        if (f.CategoriaId is int categoria) productos = productos.Where(p => p.CategoriaId == categoria);
        if (f.PrecioMinimo is decimal min) productos = productos.Where(p => p.Precio >= min);
        if (f.PrecioMaximo is decimal max) productos = productos.Where(p => p.Precio <= max);
        if (f.SoloConStock) productos = productos.Where(p => p.Stock > 0);
        return productos;
    }

    /// <summary>La búsqueda completa: filtros + conteo + página. Dos consultas a la base (Count y la página), no 39 filas.</summary>
    public static async Task<Pagina<ProductoEnLista>> BuscarAsync(IMusaLectura db, FiltroProductos f, CancellationToken ct)
    {
        var filtrados = Aplicar(db.Productos, f);
        var total = await filtrados.CountAsync(ct);
        var tamano = Math.Clamp(f.Tamano, 1, 50);
        var pagina = Math.Max(1, f.Pagina);
        var filas = await filtrados.OrderBy(p => p.NombreProducto)
                                   .Skip((pagina - 1) * tamano).Take(tamano)   // Skip/Take → OFFSET … FETCH
                                   .Select(p => new ProductoEnLista(p.ProductoId, p.CodigoProducto, p.NombreProducto, p.Categoria.NombreCategoria, p.Precio, p.Stock))
                                   .ToListAsync(ct);
        return new Pagina<ProductoEnLista>(filas, total, pagina, tamano);
    }
}

/// <summary>
/// Combinar Expression&lt;Func&lt;T, bool&gt;&gt; en tiempo de ejecución (O, Y) sin perder la traducción a SQL.
/// Cada expresión trae su propio parámetro «p»; para unirlas hay que reemplazar el de la derecha por el de la
/// izquierda (un ExpressionVisitor). Expression.Invoke también funciona en EF Core, pero deja un árbol más difícil de leer.
/// </summary>
public static class Predicado
{
    public static Expression<Func<T, bool>> O<T>(this Expression<Func<T, bool>> a, Expression<Func<T, bool>> b) => Unir(a, b, Expression.OrElse);
    public static Expression<Func<T, bool>> Y<T>(this Expression<Func<T, bool>> a, Expression<Func<T, bool>> b) => Unir(a, b, Expression.AndAlso);

    private static Expression<Func<T, bool>> Unir<T>(Expression<Func<T, bool>> a, Expression<Func<T, bool>> b, Func<Expression, Expression, BinaryExpression> operador)
    {
        var cuerpoB = new ReemplazarParametro(b.Parameters[0], a.Parameters[0]).Visit(b.Body);
        return Expression.Lambda<Func<T, bool>>(operador(a.Body, cuerpoB), a.Parameters);
    }

    private sealed class ReemplazarParametro(ParameterExpression viejo, ParameterExpression nuevo) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == viejo ? nuevo : base.VisitParameter(node);
    }
}

// ═══════════════ 5 · Paralelismo y rendimiento ═══════════════
public static class Rendimiento
{
    /// <summary>
    /// PLINQ para trabajo de CPU, sin efectos secundarios, sobre datos YA en memoria. AsOrdered conserva el orden
    /// de entrada (cuesta un poco). Para E/S (la base) no sirve: ahí se usa async.
    /// </summary>
    public static decimal[] PuntajesEnParalelo(IReadOnlyList<decimal> totales) =>
        [.. totales.AsParallel().AsOrdered().Select(PuntajeCostoso)];

    public static decimal[] PuntajesSecuencial(IReadOnlyList<decimal> totales) => [.. totales.Select(PuntajeCostoso)];

    // Un cálculo deliberadamente pesado (CPU), determinista y sin estado compartido: apto para paralelizar.
    private static decimal PuntajeCostoso(decimal total)
    {
        var x = (double)total;
        for (var i = 0; i < 20_000; i++) x = Math.Sqrt(x * x + i) % 10_000;
        return Math.Round((decimal)x, 2);
    }

    /// <summary>
    /// Un operador propio con yield return: el acumulado corriente (como SUM() OVER (ORDER BY …) del ejercicio 44),
    /// en streaming: entrega cada elemento con su acumulado sin esperar a leer el resto.
    /// </summary>
    public static IEnumerable<(T Elemento, decimal Acumulado)> ConAcumulado<T>(this IEnumerable<T> fuente, Func<T, decimal> valor)
    {
        var acumulado = 0m;
        foreach (var e in fuente)
        {
            acumulado += valor(e);
            yield return (e, acumulado);
        }
    }

    /// <summary>✗ Múltiples enumeraciones: cada recorrido de un IEnumerable diferido vuelve a ejecutar TODO.</summary>
    public static (int Recorridos, int Ejecuciones) EnumerarDosVeces(IEnumerable<int> fuente, bool materializar)
    {
        var ejecuciones = 0;
        IEnumerable<int> consulta = fuente.Select(n => { ejecuciones++; return n * 2; });
        if (materializar) consulta = consulta.ToList();        // ✓ una sola ejecución, reutilizable
        _ = consulta.Count();
        _ = consulta.Sum();
        return (2, ejecuciones);
    }
}
