using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application.Modelo;

namespace Musa.Consultas.Application.Ejercicios;

/// <summary>Una fila de la «vista» vw_VentasDetalle. Con propiedades init (no constructor): EF puede filtrar y agrupar por ellas.</summary>
public sealed record VentaDetalle
{
    public int PedidoId { get; init; }
    public DateTime FechaPedido { get; init; }
    public string Estado { get; init; } = "";
    public int ClienteId { get; init; }
    public string Cliente { get; init; } = "";
    public string Sucursal { get; init; } = "";
    public string PaisSucursal { get; init; } = "";
    public string Producto { get; init; } = "";
    public string Categoria { get; init; } = "";
    public int Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
    public decimal Subtotal { get; init; }
}

public sealed record ClienteGasto
{
    public int ClienteId { get; init; }
    public string Nombre { get; init; } = "";
    public string Apellido { get; init; } = "";
    public decimal TotalGastado { get; init; }
}

public sealed record VentasPorCategoria(string Categoria, decimal Ventas);
public sealed record PedidoDeCorporativo(int ClienteId, string Nombre, string Apellido, int PedidoId, DateTime FechaPedido, decimal Total);
public sealed record VentasSucursalAnio(int SucursalId, string NombreSucursal, int Pedidos, decimal Ventas);
public sealed record ResumenCliente(int NumPedidos, decimal TotalGastado, DateTime? UltimoPedido);
public sealed record Segmento(string Nombre, int Clientes, decimal Total);
public sealed record ProductoAReponer(string NombreProducto, int Unidades, int Stock, string Estado);
public sealed record StockBajo(int ProductoId, string NombreProducto, int Stock);
public sealed record MesDeSucursal(DateOnly Mes, int Pedidos, decimal Ventas);
public sealed record PedidoBuscado(int PedidoId, int ClienteId, int SucursalId, DateTime FechaPedido, string Estado, decimal Total);
public sealed record PedidoDeCliente(int PedidoId, DateTime FechaPedido, string Estado, decimal Total);

/// <summary>
/// Nivel experto · 61 a 69, 79 y 80: los objetos programables de SQL Server y su equivalente en C#.
///
/// Una vista, una función o un procedimiento son CÓDIGO que vive en la base. En C# ese código vive en la aplicación, pero
/// sin perder lo que los hace valiosos: una «vista» es un método que devuelve IQueryable (se compone y se traduce entero),
/// una «función escalar» es una Expression reutilizable, un «procedimiento con parámetros opcionales» es una consulta que
/// agrega filtros con if. La base no se modifica: nada de CREATE VIEW ni CREATE PROCEDURE.
///
/// Los ejercicios 70 a 78 (transacciones, triggers, MERGE…) ESCRIBEN: viven en las células Catálogo y Ventas.
/// </summary>
public static class NivelExperto
{
    private const string Nivel = "Experto";

    // ── 61 · VISTA → un método que devuelve IQueryable. Como la vista, no guarda datos: es una consulta con nombre. ──
    // Y se COMPONE: quien la usa agrega Where y GroupBy, y EF manda UN solo SELECT con todo junto.
    public static IQueryable<VentaDetalle> VentasDetalle(IMusaLectura db) =>
        db.DetallePedidos.Select(d => new VentaDetalle
        {
            PedidoId = d.PedidoId,
            FechaPedido = d.Pedido.FechaPedido,
            Estado = d.Pedido.Estado,
            ClienteId = d.Pedido.ClienteId,
            Cliente = d.Pedido.Cliente.Nombre + " " + d.Pedido.Cliente.Apellido,
            Sucursal = d.Pedido.Sucursal.NombreSucursal,
            PaisSucursal = d.Pedido.Sucursal.Pais.NombrePais,
            Producto = d.Producto.NombreProducto,
            Categoria = d.Producto.Categoria.NombreCategoria,
            Cantidad = d.Cantidad,
            PrecioUnitario = d.PrecioUnitario,
            Subtotal = d.Cantidad * d.PrecioUnitario,
        });

    public static IQueryable<VentasPorCategoria> E61_VistaDeVentas(IMusaLectura db) =>
        VentasDetalle(db).Where(v => v.Estado != "Cancelado")
                         .GroupBy(v => v.Categoria)
                         .Select(g => new { Categoria = g.Key, Ventas = g.Sum(v => v.Subtotal) })
                         .OrderByDescending(x => x.Ventas)
                         .Select(x => new VentasPorCategoria(x.Categoria, x.Ventas));

    // ── 62 · FUNCIÓN ESCALAR → una Expression guardada en un campo. Es DATO (un árbol), no código compilado: cualquier
    // consulta puede usarla en su Select y EF la «inlinea» como subconsulta correlacionada. Es justo lo que SQL Server 2019+
    // intenta hacer con las funciones escalares (inlining), pero aquí está garantizado.
    public static readonly Expression<Func<Cliente, ClienteGasto>> ConTotalGastado = c => new ClienteGasto
    {
        ClienteId = c.ClienteId,
        Nombre = c.Nombre,
        Apellido = c.Apellido,
        // ISNULL(SUM(Total), 0): Sum sobre decimal? devuelve null si no hay filas; ?? 0 se traduce a COALESCE.
        TotalGastado = c.Pedidos.Where(p => p.Estado != "Cancelado").Sum(p => (decimal?)p.Total) ?? 0,
    };

    public static IQueryable<ClienteGasto> E62_FuncionEscalarTotalDelCliente(IMusaLectura db) =>
        db.Clientes.Select(ConTotalGastado).OrderByDescending(c => c.TotalGastado).Take(5);

    // ── 63 · FUNCIÓN DE TABLA (inline) → una Expression con parámetros que se aplica a una navegación con AsQueryable().
    // «Ambas fechas incluidas» se escribe como [desde, hasta + 1 día): el rango sargable de siempre.
    public static Expression<Func<Pedido, bool>> EntreFechas(DateOnly desde, DateOnly hasta)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return p => p.FechaPedido >= inicio && p.FechaPedido < fin;
    }

    /// <summary>dbo.fn_PedidosCliente(@ClienteID, @Desde, @Hasta) como método: lo que devuelve sigue siendo componible.</summary>
    public static IQueryable<PedidoDeCliente> PedidosCliente(IMusaLectura db, int clienteId, DateOnly desde, DateOnly hasta) =>
        db.Pedidos.Where(p => p.ClienteId == clienteId).Where(EntreFechas(desde, hasta))
                  .OrderBy(p => p.FechaPedido)
                  .Select(p => new PedidoDeCliente(p.PedidoId, p.FechaPedido, p.Estado, p.Total));

    // El CROSS APPLY dbo.fn_PedidosCliente(c.ClienteID, …): la MISMA Expression sobre c.Pedidos (AsQueryable la acepta).
    public static IQueryable<PedidoDeCorporativo> E63_FuncionDeTablaPedidosEntreFechas(IMusaLectura db)
    {
        var diciembre = EntreFechas(new DateOnly(2024, 12, 1), new DateOnly(2024, 12, 31));
        return from c in db.Clientes
               where c.TipoCliente.NombreTipo == "Corporativo"
               from f in c.Pedidos.AsQueryable().Where(diciembre)
               orderby f.FechaPedido
               select new PedidoDeCorporativo(c.ClienteId, c.Nombre, c.Apellido, f.PedidoId, f.FechaPedido, f.Total);
    }

    // ── 64 · PROCEDIMIENTO CON PARÁMETRO OPCIONAL → el filtro se AGREGA solo si llega el valor. Es mejor que el patrón
    // «(@SucursalID IS NULL OR col = @SucursalID)»: cada combinación genera su propio SQL y su propio plan (no hace falta
    // OPTION (RECOMPILE)).
    public static IQueryable<VentasSucursalAnio> VentasPorSucursal(IMusaLectura db, int anio, int? sucursalId = null)
    {
        var pedidos = db.Pedidos.Where(p => p.Estado != "Cancelado"
                                         && p.FechaPedido >= new DateTime(anio, 1, 1) && p.FechaPedido < new DateTime(anio + 1, 1, 1));
        if (sucursalId is int id) pedidos = pedidos.Where(p => p.SucursalId == id);
        return pedidos.GroupBy(p => new { p.SucursalId, p.Sucursal.NombreSucursal })
                      .Select(g => new { g.Key.SucursalId, g.Key.NombreSucursal, Pedidos = g.Count(), Ventas = g.Sum(p => p.Total) })
                      .OrderByDescending(x => x.Ventas)
                      .Select(x => new VentasSucursalAnio(x.SucursalId, x.NombreSucursal, x.Pedidos, x.Ventas));
    }

    public static IQueryable<VentasSucursalAnio> E64_ProcedimientoConParametroOpcional(IMusaLectura db) => VentasPorSucursal(db, 2024);

    // ── 65 · PARÁMETROS DE SALIDA → una TUPLA con nombre como valor de retorno. Nada de «ref» ni «out»: en C# moderno
    // varios resultados se devuelven juntos y se deconstruyen: var (n, total, ultimo) = await ResumenClienteAsync(…).
    public static async Task<(int NumPedidos, decimal TotalGastado, DateTime? UltimoPedido)> ResumenClienteAsync(
        IMusaLectura db, int clienteId, CancellationToken ct)
    {
        var fila = await db.Pedidos.Where(p => p.ClienteId == clienteId && p.Estado != "Cancelado")
                                   .GroupBy(_ => 1)
                                   .Select(g => new { N = g.Count(), Total = g.Sum(p => p.Total), Ultimo = g.Max(p => p.FechaPedido) })
                                   .FirstOrDefaultAsync(ct);
        // Sin pedidos no hay grupo: SQL devolvería COUNT 0 y MAX NULL; aquí se arma el mismo «vacío» a mano.
        return fila is null ? (0, 0m, null) : (fila.N, fila.Total, fila.Ultimo);
    }

    public static async Task<IReadOnlyList<ResumenCliente>> E65_ParametrosDeSalida(IMusaLectura db, CancellationToken ct)
    {
        var (n, total, ultimo) = await ResumenClienteAsync(db, 33, ct);   // deconstrucción
        return [new ResumenCliente(n, total, ultimo)];
    }

    // ── 66 · TABLA TEMPORAL → ToListAsync: el resultado intermedio vive en la memoria de TU proceso (no en tempdb).
    // La segmentación usa PATRONES RELACIONALES (>= 3000): un switch que se lee como la tabla de reglas del negocio.
    public static string SegmentoPorGasto(decimal gastado) => gastado switch
    {
        >= 3000 => "Alto",
        >= 1000 => "Medio",
        _ => "Bajo",
    };

    public static async Task<IReadOnlyList<Segmento>> E66_TablaTemporalParaSegmentar(IMusaLectura db, CancellationToken ct)
    {
        var gasto2024 = await db.Pedidos   // ← el «#Gasto2024»: 58 filas en una List<>
            .Where(p => p.Estado != "Cancelado" && p.FechaPedido >= new DateTime(2024, 1, 1) && p.FechaPedido < new DateTime(2025, 1, 1))
            .GroupBy(p => p.ClienteId)
            .Select(g => new { ClienteId = g.Key, Pedidos = g.Count(), Gastado = g.Sum(p => p.Total) })
            .ToListAsync(ct);
        return [.. gasto2024.GroupBy(x => SegmentoPorGasto(x.Gastado))
                            .Select(g => new Segmento(g.Key, g.Count(), g.Sum(x => x.Gastado)))
                            .OrderByDescending(s => s.Total)];
    }

    // ── 67 · VARIABLE DE TABLA → una lista pequeña de ids que viaja a SQL como UN parámetro JSON (OPENJSON, EF 8+).
    // ids.Contains(p.ProductoId) ya no genera IN (@p0, @p1, …): el plan es el mismo tenga 3 o 300 elementos.
    public static async Task<IReadOnlyList<ProductoAReponer>> E67_VariableDeTabla(IMusaLectura db, CancellationToken ct)
    {
        var top = await db.DetallePedidos.GroupBy(d => d.ProductoId)
                                         .Select(g => new { ProductoId = g.Key, Unidades = g.Sum(d => d.Cantidad) })
                                         .OrderByDescending(x => x.Unidades).Take(10)
                                         .ToListAsync(ct);
        var ids = top.Select(t => t.ProductoId).ToArray();
        var productos = await db.Productos.Where(p => ids.Contains(p.ProductoId))
                                          .ToDictionaryAsync(p => p.ProductoId, ct);
        return [.. from t in top
                   let p = productos[t.ProductoId]
                   orderby t.Unidades descending
                   select new ProductoAReponer(p.NombreProducto, t.Unidades, p.Stock, p.Stock < t.Unidades ? "Reponer" : "OK")];
    }

    // ── 68 · IF / ELSE con variables → un switch sobre una TUPLA con patrones. Se lee como la tabla de decisiones:
    // (sin fila) → No existe; (stock < 20) → Reponer; el resto → OK. Pero la versión preferida es la de CONJUNTOS (E68).
    public static string Diagnosticar(int? stock, string? nombre) => (stock, nombre) switch
    {
        (null, _) => "No existe",
        ( < 20, var n) => $"Reponer: {n} (stock {stock})",
        (_, var n) => $"OK: {n}",
    };

    public static async Task<string> DiagnosticarProductoAsync(IMusaLectura db, int productoId, CancellationToken ct)
    {
        var p = await db.Productos.Where(x => x.ProductoId == productoId)
                                  .Select(x => new { x.Stock, x.NombreProducto })
                                  .FirstOrDefaultAsync(ct);
        return Diagnosticar(p?.Stock, p?.NombreProducto);   // ?. : si no hay fila, los dos llegan null
    }

    public static IQueryable<StockBajo> E68_IfElseConVariables(IMusaLectura db) =>
        db.Productos.Where(p => p.Stock < 20).OrderBy(p => p.Stock)
                    .Select(p => new StockBajo(p.ProductoId, p.NombreProducto, p.Stock));

    // ── 69 · WHILE → un ITERADOR. yield return genera los 12 meses bajo demanda: el compilador escribe la máquina de
    // estados que el WHILE escribe a mano. Después, un LEFT JOIN en memoria rellena los meses sin pedidos con 0.
    public static IEnumerable<DateOnly> MesesDe(int anio)
    {
        for (var m = new DateOnly(anio, 1, 1); m.Year == anio; m = m.AddMonths(1))
            yield return m;
    }

    public static async Task<IReadOnlyList<MesDeSucursal>> E69_WhileCalendarioDeMeses(IMusaLectura db, CancellationToken ct)
    {
        var conPedidos = await db.Pedidos.Where(p => p.SucursalId == 16 && p.FechaPedido >= new DateTime(2024, 1, 1) && p.FechaPedido < new DateTime(2025, 1, 1))
                                         .GroupBy(p => p.FechaPedido.Month)
                                         .Select(g => new { Mes = g.Key, Pedidos = g.Count(), Ventas = g.Sum(p => p.Total) })
                                         .ToDictionaryAsync(x => x.Mes, ct);
        return [.. MesesDe(2024).Select(m => conPedidos.TryGetValue(m.Month, out var x)
                                              ? new MesDeSucursal(m, x.Pedidos, x.Ventas)
                                              : new MesDeSucursal(m, 0, 0m))];
    }

    // ── 79 · SQL DINÁMICO SEGURO → el mismo patrón que el 64, con tres filtros opcionales. Los VALORES siempre viajan
    // como parámetros (@__estado_0…), jamás pegados al texto: no hay SQL injection posible aunque el texto del SQL cambie.
    public static IQueryable<PedidoBuscado> BuscarPedidos(IMusaLectura db, string? estado = null, int? sucursalId = null, DateOnly? desde = null)
    {
        var q = db.Pedidos.AsQueryable();
        if (estado is not null) q = q.Where(p => p.Estado == estado);
        if (sucursalId is int s) q = q.Where(p => p.SucursalId == s);
        if (desde is DateOnly d)
        {
            var inicio = d.ToDateTime(TimeOnly.MinValue);
            q = q.Where(p => p.FechaPedido >= inicio);
        }
        return q.OrderBy(p => p.FechaPedido)
                .Select(p => new PedidoBuscado(p.PedidoId, p.ClienteId, p.SucursalId, p.FechaPedido, p.Estado, p.Total));
    }

    public static IQueryable<PedidoBuscado> E79_SqlDinamicoSeguro(IMusaLectura db) =>
        BuscarPedidos(db, estado: "Enviado", desde: new DateOnly(2024, 10, 1));

    // ── 80 · ÍNDICES → el índice vive en la base, pero la consulta que lo necesita vive aquí. TagWith deja un comentario
    // en el SQL generado: en el Query Store o en un trace, se sabe qué código de C# mandó esa consulta y qué índice espera.
    public static IQueryable<PedidoDeCliente> E80_IndicesParaUnaConsultaFrecuente(IMusaLectura db) =>
        db.Pedidos.TagWith("Consulta frecuente: pedidos de un cliente en un rango. Índice esperado: IX_Pedidos_Cliente_Fecha (ClienteID, FechaPedido) INCLUDE (Estado, Total)")
                  .Where(p => p.ClienteId == 81 && p.FechaPedido >= new DateTime(2024, 1, 1) && p.FechaPedido < new DateTime(2025, 1, 1))
                  .Select(p => new PedidoDeCliente(p.PedidoId, p.FechaPedido, p.Estado, p.Total));

    private const string CuerpoDeLaVista =
        "SELECT pe.PedidoID, pe.FechaPedido, pe.Estado, c.ClienteID, CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente, s.NombreSucursal AS Sucursal, pa.NombrePais AS PaisSucursal, pr.NombreProducto AS Producto, ca.NombreCategoria AS Categoria, d.Cantidad, d.PrecioUnitario, d.Cantidad * d.PrecioUnitario AS Subtotal FROM DetallePedidos d JOIN Pedidos pe ON pe.PedidoID = d.PedidoID JOIN Clientes c ON c.ClienteID = pe.ClienteID JOIN Sucursales s ON s.SucursalID = pe.SucursalID JOIN Paises pa ON pa.PaisID = s.PaisID JOIN Productos pr ON pr.ProductoID = d.ProductoID JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID";

    public static IReadOnlyList<Ejercicio> Todos { get; } =
    [
        Catalogar.Traducida(Nivel, 61, "Vista de ventas", "CREATE VIEW", "Un método que devuelve IQueryable: la vista que se compone",
            "SELECT Categoria, SUM(Subtotal) AS Ventas FROM (" + CuerpoDeLaVista + ") v WHERE Estado <> 'Cancelado' GROUP BY Categoria ORDER BY Ventas DESC;",
            E61_VistaDeVentas, enLinea: true),
        Catalogar.Traducida(Nivel, 62, "Función escalar: total del cliente", "CREATE FUNCTION … RETURNS DECIMAL", "Una Expression reutilizable en el Select (inlining garantizado)",
            "SELECT TOP (5) c.ClienteID, c.Nombre, c.Apellido, (SELECT ISNULL(SUM(Total), 0) FROM Pedidos p WHERE p.ClienteID = c.ClienteID AND p.Estado <> 'Cancelado') AS TotalGastado FROM Clientes c ORDER BY TotalGastado DESC;",
            E62_FuncionEscalarTotalDelCliente, enLinea: true),
        Catalogar.Traducida(Nivel, 63, "Función de tabla: pedidos entre fechas", "RETURNS TABLE · CROSS APPLY", "Expression con parámetros sobre c.Pedidos.AsQueryable()",
            "SELECT c.ClienteID, c.Nombre, c.Apellido, f.PedidoID, f.FechaPedido, f.Total FROM Clientes c JOIN TiposCliente t ON t.TipoClienteID = c.TipoClienteID CROSS APPLY (SELECT PedidoID, FechaPedido, Estado, Total FROM Pedidos WHERE ClienteID = c.ClienteID AND FechaPedido >= '2024-12-01' AND FechaPedido < DATEADD(DAY, 1, CAST('2024-12-31' AS DATE))) f WHERE t.NombreTipo = 'Corporativo' ORDER BY f.FechaPedido;",
            E63_FuncionDeTablaPedidosEntreFechas, enLinea: true),
        Catalogar.Traducida(Nivel, 64, "Procedimiento con parámetro opcional", "Parámetro opcional · (@p IS NULL OR …)", "Agregar el Where solo si llega el valor",
            "DECLARE @Anio INT = 2024, @SucursalID INT = NULL; SELECT s.SucursalID, s.NombreSucursal, COUNT(*) AS Pedidos, SUM(p.Total) AS Ventas FROM dbo.Pedidos p JOIN dbo.Sucursales s ON s.SucursalID = p.SucursalID WHERE p.Estado <> 'Cancelado' AND p.FechaPedido >= DATEFROMPARTS(@Anio, 1, 1) AND p.FechaPedido < DATEFROMPARTS(@Anio + 1, 1, 1) AND (@SucursalID IS NULL OR p.SucursalID = @SucursalID) GROUP BY s.SucursalID, s.NombreSucursal ORDER BY Ventas DESC OPTION (RECOMPILE);",
            E64_ProcedimientoConParametroOpcional, enLinea: true),
        Catalogar.Hibrida<ResumenCliente>(Nivel, 65, "Parámetros de salida", "OUTPUT", "Una tupla con nombre como retorno + deconstrucción",
            "SELECT COUNT(*) AS NumPedidos, ISNULL(SUM(Total), 0) AS TotalGastado, MAX(FechaPedido) AS UltimoPedido FROM dbo.Pedidos WHERE ClienteID = 33 AND Estado <> 'Cancelado';",
            E65_ParametrosDeSalida, enLinea: true),
        Catalogar.Hibrida<Segmento>(Nivel, 66, "Tabla temporal para segmentar", "#tabla temporal · SELECT INTO", "ToListAsync = la «temporal»; switch con patrones relacionales",
            "DROP TABLE IF EXISTS #Gasto2024; SELECT ClienteID, COUNT(*) AS Pedidos, SUM(Total) AS Gastado INTO #Gasto2024 FROM Pedidos WHERE Estado <> 'Cancelado' AND FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01' GROUP BY ClienteID; CREATE CLUSTERED INDEX IX_Gasto ON #Gasto2024 (Gastado DESC); SELECT Segmento, COUNT(*) AS Clientes, SUM(Gastado) AS Total FROM (SELECT CASE WHEN Gastado >= 3000 THEN 'Alto' WHEN Gastado >= 1000 THEN 'Medio' ELSE 'Bajo' END AS Segmento, Gastado FROM #Gasto2024) x GROUP BY Segmento ORDER BY Total DESC;",
            E66_TablaTemporalParaSegmentar),
        Catalogar.Hibrida<ProductoAReponer>(Nivel, 67, "Variable de tabla", "DECLARE @t TABLE", "Lista de ids → un parámetro JSON (OPENJSON)",
            "DECLARE @Top TABLE (ProductoID INT PRIMARY KEY, Unidades INT NOT NULL); INSERT INTO @Top (ProductoID, Unidades) SELECT TOP (10) ProductoID, SUM(Cantidad) FROM DetallePedidos GROUP BY ProductoID ORDER BY SUM(Cantidad) DESC; SELECT pr.NombreProducto, t.Unidades, pr.Stock, CASE WHEN pr.Stock < t.Unidades THEN 'Reponer' ELSE 'OK' END AS Estado FROM @Top t JOIN Productos pr ON pr.ProductoID = t.ProductoID ORDER BY t.Unidades DESC;",
            E67_VariableDeTabla, empates: true),
        Catalogar.Traducida(Nivel, 68, "IF / ELSE con variables", "IF … ELSE · lógica por conjuntos", "switch sobre una tupla; mejor un Where",
            "DECLARE @ProductoID INT = 14, @Stock INT, @Nombre NVARCHAR(120); SELECT @Stock = Stock, @Nombre = NombreProducto FROM Productos WHERE ProductoID = @ProductoID; IF @Stock IS NULL PRINT 'No existe'; ELSE IF @Stock < 20 PRINT CONCAT('Reponer: ', @Nombre, ' (stock ', @Stock, ')'); ELSE PRINT CONCAT('OK: ', @Nombre); SELECT ProductoID, NombreProducto, Stock FROM Productos WHERE Stock < 20 ORDER BY Stock;",
            E68_IfElseConVariables, empates: true),
        Catalogar.Hibrida<MesDeSucursal>(Nivel, 69, "WHILE: calendario de meses", "WHILE · LEFT JOIN con el filtro en el ON", "Un iterador (yield) + LEFT JOIN en memoria",
            "DECLARE @Meses TABLE (Mes DATE PRIMARY KEY); DECLARE @m DATE = '2024-01-01'; WHILE @m < '2025-01-01' BEGIN INSERT INTO @Meses (Mes) VALUES (@m); SET @m = DATEADD(MONTH, 1, @m); END; SELECT m.Mes, COUNT(p.PedidoID) AS Pedidos, ISNULL(SUM(p.Total), 0) AS Ventas FROM @Meses m LEFT JOIN Pedidos p ON p.FechaPedido >= m.Mes AND p.FechaPedido < DATEADD(MONTH, 1, m.Mes) AND p.SucursalID = 16 GROUP BY m.Mes ORDER BY m.Mes;",
            E69_WhileCalendarioDeMeses),
        Catalogar.Traducida(Nivel, 79, "SQL dinámico seguro", "sp_executesql con parámetros", "Componer IQueryable con if: el texto cambia, los valores no se pegan",
            "DECLARE @Estado NVARCHAR(20) = N'Enviado', @SucursalID INT = NULL, @Desde DATE = '2024-10-01'; DECLARE @sql NVARCHAR(MAX) = N'SELECT PedidoID, ClienteID, SucursalID, FechaPedido, Estado, Total FROM dbo.Pedidos WHERE 1 = 1'; IF @Estado IS NOT NULL SET @sql += N' AND Estado = @Estado'; IF @SucursalID IS NOT NULL SET @sql += N' AND SucursalID = @SucursalID'; IF @Desde IS NOT NULL SET @sql += N' AND FechaPedido >= @Desde'; SET @sql += N' ORDER BY FechaPedido;'; EXEC sys.sp_executesql @sql, N'@Estado NVARCHAR(20), @SucursalID INT, @Desde DATE', @Estado, @SucursalID, @Desde;",
            E79_SqlDinamicoSeguro),
        Catalogar.Traducida(Nivel, 80, "Índices para una consulta frecuente", "Índice cubriente · índice filtrado", "TagWith: la consulta se firma en el SQL",
            "SELECT PedidoID, FechaPedido, Estado, Total FROM dbo.Pedidos WHERE ClienteID = 81 AND FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01';",
            E80_IndicesParaUnaConsultaFrecuente, empates: true),
    ];
}
