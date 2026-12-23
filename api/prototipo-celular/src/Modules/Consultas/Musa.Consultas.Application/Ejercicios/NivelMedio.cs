using Musa.Consultas.Application.Modelo;

namespace Musa.Consultas.Application.Ejercicios;

// Filas del nivel medio: records posicionales con las columnas del SELECT oficial, en el mismo orden.
public sealed record PedidoConNombres(int PedidoId, DateTime FechaPedido, string Cliente, string NombreSucursal, decimal Total);
public sealed record ProductoDeCategoria(string NombreCategoria, string NombreProducto, decimal Precio);
public sealed record PedidoAtendido(int PedidoId, DateTime FechaPedido, decimal Total, string Empleado, string Cargo);
public sealed record ConteoYTotal(int Pedidos, decimal TotalVendido);
public sealed record PedidosPorEstado(string Estado, int Pedidos);
public sealed record VentasDeGrupo(string Nombre, int Pedidos, decimal Ventas);
public sealed record ClienteFrecuente(int ClienteId, string Nombre, string Apellido, int Pedidos);
public sealed record ClienteSinPedidos(int ClienteId, string Nombre, string Apellido, DateOnly FechaRegistro);
public sealed record UnidadesDeProducto(string NombreProducto, int Unidades);
public sealed record ImporteDeCategoria(string NombreCategoria, decimal Importe);
public sealed record VentasDelMes(int Anio, int Mes, int Pedidos, decimal Ventas);
public sealed record ConteoPorRango(string Rango, int Productos);
public sealed record LineaDeDetalle(string NombreProducto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);
public sealed record CompraEnElExtranjero(int ClienteId, string Nombre, string Apellido, string PaisSucursal, string NombreSucursal);
public sealed record EmpleadoConPedidos(int EmpleadoId, string Nombre, string Apellido, string Cargo, int Pedidos);
public sealed record TicketPorTipo(string NombreTipo, int Pedidos, decimal TicketPromedio);
public sealed record PrecioCobradoVsActual(int PedidoId, string NombreProducto, decimal PrecioCobrado, decimal PrecioActual, decimal Diferencia);
public sealed record PrimeraCompra(int ClienteId, string Nombre, string Apellido, DateOnly FechaRegistro, DateTime PrimerPedido, int Dias);

/// <summary>
/// Nivel medio · ejercicios 21 a 40: JOIN, GROUP BY / HAVING, LEFT JOIN, CASE y subconsultas.
/// La idea central: en LINQ casi nunca se escribe un JOIN. Se NAVEGA (p.Cliente.Nombre) y EF escribe el JOIN siguiendo
/// las FK del modelo, igual que tú sigues las flechas del diagrama ER.
/// </summary>
public static class NivelMedio
{
    private const string Nivel = "Medio";

    // 21 · INNER JOIN de 3 tablas → dos navegaciones (p.Cliente, p.Sucursal). EF genera dos INNER JOIN porque las FK son NOT NULL.
    public static IQueryable<PedidoConNombres> E21_PedidosConNombres(IMusaLectura db) =>
        db.Pedidos.OrderByDescending(p => p.FechaPedido).Take(10)
                  .Select(p => new PedidoConNombres(p.PedidoId, p.FechaPedido, p.Cliente.Nombre + " " + p.Cliente.Apellido,
                                                    p.Sucursal.NombreSucursal, p.Total));

    // 22 · Relación 1:N → la navegación va del lado «muchos» (Producto) al «uno» (Categoria).
    public static IQueryable<ProductoDeCategoria> E22_ProductosYSuCategoria(IMusaLectura db) =>
        db.Productos.OrderBy(p => p.Categoria.NombreCategoria).ThenByDescending(p => p.Precio)
                    .Select(p => new ProductoDeCategoria(p.Categoria.NombreCategoria, p.NombreProducto, p.Precio));

    // 23 · JOIN + WHERE por ID → filtrar por la clave, no por el nombre (hay DOS clientas llamadas Catalina Vargas).
    public static IQueryable<PedidoAtendido> E23_QuienAtendioAUnCliente(IMusaLectura db) =>
        db.Pedidos.Where(p => p.ClienteId == 100)
                  .OrderBy(p => p.FechaPedido)
                  .Select(p => new PedidoAtendido(p.PedidoId, p.FechaPedido, p.Total, p.Empleado.Nombre + " " + p.Empleado.Apellido, p.Empleado.Cargo));

    // 24 · Agregados sin GROUP BY → un solo grupo (GroupBy(_ => 1)) para devolver COUNT y SUM en la misma fila.
    public static IQueryable<ConteoYTotal> E24_ComprasFueraDeUnaSucursal(IMusaLectura db) =>
        db.Pedidos.Where(p => p.Sucursal.NombreSucursal != "Sucursal Palermo")
                  .GroupBy(_ => 1)
                  .Select(g => new ConteoYTotal(g.Count(), g.Sum(p => p.Total)));

    // 25 · GROUP BY → GroupBy(clave). g.Key es la columna agrupada; g.Count() es COUNT(*).
    public static IQueryable<PedidosPorEstado> E25_PedidosPorEstado(IMusaLectura db) =>
        db.Pedidos.GroupBy(p => p.Estado)
                  .Select(g => new { Estado = g.Key, Pedidos = g.Count() })
                  .OrderByDescending(x => x.Pedidos)
                  .Select(x => new PedidosPorEstado(x.Estado, x.Pedidos));

    // 26 · WHERE antes de agrupar → el Where va ANTES del GroupBy (filtra filas); un Where DESPUÉS sería un HAVING.
    public static IQueryable<VentasDeGrupo> E26_VentasPorSucursal(IMusaLectura db) =>
        db.Pedidos.Where(p => p.Estado == "Completado")
                  .GroupBy(p => p.Sucursal.NombreSucursal)
                  .Select(g => new { Nombre = g.Key, Pedidos = g.Count(), Ventas = g.Sum(p => p.Total) })
                  .OrderByDescending(x => x.Ventas)
                  .Select(x => new VentasDeGrupo(x.Nombre, x.Pedidos, x.Ventas));

    // 27 · Camino de 3 tablas → p.Sucursal.Pais.NombrePais: dos saltos por las FK (Pedidos → Sucursales → Paises).
    public static IQueryable<VentasDeGrupo> E27_VentasPorPais(IMusaLectura db) =>
        db.Pedidos.Where(p => p.Estado != "Cancelado")
                  .GroupBy(p => p.Sucursal.Pais.NombrePais)
                  .Select(g => new { Nombre = g.Key, Pedidos = g.Count(), Ventas = g.Sum(p => p.Total) })
                  .OrderByDescending(x => x.Ventas)
                  .Select(x => new VentasDeGrupo(x.Nombre, x.Pedidos, x.Ventas));

    // 28 · HAVING → un Where DESPUÉS del GroupBy. La clave es un tipo anónimo: agrupar por ClienteID + nombre.
    public static IQueryable<ClienteFrecuente> E28_ClientesFrecuentes(IMusaLectura db) =>
        db.Pedidos.GroupBy(p => new { p.ClienteId, p.Cliente.Nombre, p.Cliente.Apellido })
                  .Where(g => g.Count() > 4)                                       // HAVING COUNT(*) > 4
                  .Select(g => new { g.Key.ClienteId, g.Key.Nombre, g.Key.Apellido, Pedidos = g.Count() })
                  .OrderByDescending(x => x.Pedidos).ThenBy(x => x.ClienteId)
                  .Select(x => new ClienteFrecuente(x.ClienteId, x.Nombre, x.Apellido, x.Pedidos));

    // 29 · LEFT JOIN … IS NULL → join … into + DefaultIfEmpty, y quedarse con los que no encontraron pareja.
    // (c.Pedidos.Any() negado da el mismo resultado como NOT EXISTS; aquí se muestra el LEFT JOIN que pide el enunciado.)
    public static IQueryable<ClienteSinPedidos> E29_ClientesSinPedidos(IMusaLectura db) =>
        from c in db.Clientes
        join p in db.Pedidos on c.ClienteId equals p.ClienteId into suyos
        from p in suyos.DefaultIfEmpty()
        where p == null
        orderby c.ClienteId
        select new ClienteSinPedidos(c.ClienteId, c.Nombre, c.Apellido, c.FechaRegistro);

    // 30 · SUM + TOP → GroupBy sobre el DETALLE (la tabla N:M), Sum(Cantidad) y Take.
    public static IQueryable<UnidadesDeProducto> E30_ProductosMasVendidos(IMusaLectura db) =>
        db.DetallePedidos.GroupBy(d => d.Producto.NombreProducto)
                         .Select(g => new { Nombre = g.Key, Unidades = g.Sum(d => d.Cantidad) })
                         .OrderByDescending(x => x.Unidades).Take(10)
                         .Select(x => new UnidadesDeProducto(x.Nombre, x.Unidades));

    // 31 · JOIN de 4 tablas → d.Producto.Categoria y d.Pedido: el importe con el precio COBRADO (2FN), no el de hoy.
    public static IQueryable<ImporteDeCategoria> E31_VentasPorCategoria(IMusaLectura db) =>
        db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado")
                         .GroupBy(d => d.Producto.Categoria.NombreCategoria)
                         .Select(g => new { Nombre = g.Key, Importe = g.Sum(d => d.Cantidad * d.PrecioUnitario) })
                         .OrderByDescending(x => x.Importe)
                         .Select(x => new ImporteDeCategoria(x.Nombre, x.Importe));

    // 32 · GROUP BY YEAR(), MONTH() → la clave es un anónimo { Year, Month }: EF agrupa por DATEPART(year…), DATEPART(month…).
    // En el SELECT y el GROUP BY está bien; en el WHERE se usa un rango (sargable).
    public static IQueryable<VentasDelMes> E32_PedidosPorMes(IMusaLectura db) =>
        db.Pedidos.Where(p => p.FechaPedido >= new DateTime(2024, 1, 1) && p.FechaPedido < new DateTime(2025, 1, 1))
                  .GroupBy(p => new { p.FechaPedido.Year, p.FechaPedido.Month })
                  .Select(g => new { g.Key.Year, g.Key.Month, Pedidos = g.Count(), Ventas = g.Sum(p => p.Total) })
                  .OrderBy(x => x.Year).ThenBy(x => x.Month)
                  .Select(x => new VentasDelMes(x.Year, x.Month, x.Pedidos, x.Ventas));

    // 33 · CASE + tabla derivada → el operador ?: anidado es un CASE WHEN; agrupar por esa expresión es la «tabla derivada».
    public static IQueryable<ConteoPorRango> E33_ClasificarProductosPorPrecio(IMusaLectura db) =>
        db.Productos.Select(p => p.Precio < 50 ? "Económico" : p.Precio <= 300 ? "Medio" : "Premium")
                    .GroupBy(rango => rango)
                    .Select(g => new { Rango = g.Key, Productos = g.Count() })
                    .OrderByDescending(x => x.Productos)
                    .Select(x => new ConteoPorRango(x.Rango, x.Productos));

    // 34 · Subconsulta NO correlacionada → db.Productos.Average(…) DENTRO del Where: EF la escribe como (SELECT AVG(…)).
    // Si se calculara antes con await AverageAsync(), serían dos viajes a la base.
    public static IQueryable<ProductoPrecio> E34_PorEncimaDelPromedio(IMusaLectura db)
    {
        var productos = db.Productos;
        return productos.Where(p => p.Precio > productos.Average(x => x.Precio))
                        .OrderByDescending(p => p.Precio)
                        .Select(p => new ProductoPrecio(p.NombreProducto, p.Precio));
    }

    // 35 · Detalle de un pedido → el subtotal se calcula en SQL (Cantidad * PrecioUnitario). El T-SQL oficial no ordena.
    public static IQueryable<LineaDeDetalle> E35_DetalleDeUnPedido(IMusaLectura db) =>
        db.DetallePedidos.Where(d => d.PedidoId == 1)
                         .Select(d => new LineaDeDetalle(d.Producto.NombreProducto, d.Cantidad, d.PrecioUnitario, d.Cantidad * d.PrecioUnitario));

    // 36 · La misma tabla dos veces (Paises pc / ps) → dos navegaciones distintas: c.Pais y p.Sucursal.Pais. EF pone los alias.
    public static IQueryable<CompraEnElExtranjero> E36_ClientesQueCompranEnElExtranjero(IMusaLectura db) =>
        (from c in db.Clientes
         where c.Pais.NombrePais == "Chile"
         from p in c.Pedidos                                    // SelectMany por la navegación: un JOIN
         where p.Sucursal.PaisId != c.PaisId
         select new { c.ClienteId, c.Nombre, c.Apellido, PaisSucursal = p.Sucursal.Pais.NombrePais, p.Sucursal.NombreSucursal })
        .Distinct()
        .OrderBy(x => x.ClienteId)
        .Select(x => new CompraEnElExtranjero(x.ClienteId, x.Nombre, x.Apellido, x.PaisSucursal, x.NombreSucursal));

    // 37 · LEFT JOIN + COUNT(columna) → una subconsulta COUNT correlacionada por empleado: el que no atendió a nadie da 0,
    // nunca 1 (el error clásico de COUNT(*) con LEFT JOIN no puede ocurrir).
    public static IQueryable<EmpleadoConPedidos> E37_PedidosAtendidosPorEmpleado(IMusaLectura db)
    {
        var pedidos = db.Pedidos;
        return db.Empleados.Select(e => new { e.EmpleadoId, e.Nombre, e.Apellido, e.Cargo, Pedidos = pedidos.Count(p => p.EmpleadoId == e.EmpleadoId) })
                           .OrderByDescending(x => x.Pedidos).ThenBy(x => x.EmpleadoId)
                           .Select(x => new EmpleadoConPedidos(x.EmpleadoId, x.Nombre, x.Apellido, x.Cargo, x.Pedidos));
    }

    // 38 · AVG + CAST → Math.Round(g.Average(…), 2): ROUND en SQL (redondea hacia afuera, igual que CAST).
    public static IQueryable<TicketPorTipo> E38_TicketPromedioPorTipoDeCliente(IMusaLectura db) =>
        db.Pedidos.Where(p => p.Estado == "Completado")
                  .GroupBy(p => p.Cliente.TipoCliente.NombreTipo)
                  .Select(g => new { Tipo = g.Key, Pedidos = g.Count(), Ticket = Math.Round(g.Average(p => p.Total), 2) })
                  .OrderByDescending(x => x.Ticket)
                  .Select(x => new TicketPorTipo(x.Tipo, x.Pedidos, x.Ticket));

    // 39 · <> entre columnas de dos tablas + ORDER BY ABS() → Math.Abs se traduce a ABS.
    public static IQueryable<PrecioCobradoVsActual> E39_PrecioCobradoVsPrecioActual(IMusaLectura db) =>
        db.DetallePedidos.Where(d => d.PrecioUnitario != d.Producto.Precio)
                         .OrderByDescending(d => Math.Abs(d.Producto.Precio - d.PrecioUnitario))
                         .Select(d => new PrecioCobradoVsActual(d.PedidoId, d.Producto.NombreProducto, d.PrecioUnitario,
                                                                 d.Producto.Precio, d.Producto.Precio - d.PrecioUnitario));

    // 40 · MIN + DATEDIFF → FuncionesSql.DiasEntre: una función DECLARADA en Application y TRADUCIDA en Infrastructure
    // (HasDbFunction). Application sigue sin saber que la base es SQL Server.
    // El T-SQL oficial ordena solo por Dias, y los clientes 15 y 19 empatan en el puesto 10 (−143 días): SQL Server corta
    // donde quiere y dos ejecuciones pueden traer clientes distintos. Un TOP sin orden ÚNICO no es determinista.
    // Por eso las dos versiones desempatan por ClienteID.
    public static IQueryable<PrimeraCompra> E40_DelRegistroALaPrimeraCompra(IMusaLectura db) =>
        db.Pedidos.GroupBy(p => new { p.ClienteId, p.Cliente.Nombre, p.Cliente.Apellido, p.Cliente.FechaRegistro })
                  .Select(g => new { g.Key.ClienteId, g.Key.Nombre, g.Key.Apellido, g.Key.FechaRegistro, Primer = g.Min(p => p.FechaPedido) })
                  .Select(x => new { x.ClienteId, x.Nombre, x.Apellido, x.FechaRegistro, x.Primer, Dias = FuncionesSql.DiasEntre(x.FechaRegistro, x.Primer) })
                  .OrderBy(x => x.Dias).ThenBy(x => x.ClienteId).Take(10)   // desempate: ver el catálogo
                  .Select(x => new PrimeraCompra(x.ClienteId, x.Nombre, x.Apellido, x.FechaRegistro, x.Primer, x.Dias));

    public static IReadOnlyList<Ejercicio> Todos { get; } =
    [
        Catalogar.Traducida(Nivel, 21, "Pedidos con nombres", "INNER JOIN de 3 tablas", "Navegación p.Cliente / p.Sucursal",
            "SELECT TOP (10) p.PedidoID, p.FechaPedido, CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente, s.NombreSucursal, p.Total FROM Pedidos p JOIN Clientes c ON c.ClienteID = p.ClienteID JOIN Sucursales s ON s.SucursalID = p.SucursalID ORDER BY p.FechaPedido DESC;",
            E21_PedidosConNombres),
        Catalogar.Traducida(Nivel, 22, "Productos y su categoría", "JOIN · relación 1:N", "Navegar del lado «muchos» al «uno»; ThenByDescending",
            "SELECT c.NombreCategoria, p.NombreProducto, p.Precio FROM Productos p JOIN Categorias c ON c.CategoriaID = p.CategoriaID ORDER BY c.NombreCategoria, p.Precio DESC;",
            E22_ProductosYSuCategoria, empates: true),
        Catalogar.Traducida(Nivel, 23, "Quién atendió a un cliente", "JOIN + WHERE por clave", "Filtrar por ID, proyectar por navegación",
            "SELECT p.PedidoID, p.FechaPedido, p.Total, CONCAT(e.Nombre, ' ', e.Apellido) AS Empleado, e.Cargo FROM Pedidos p JOIN Empleados e ON e.EmpleadoID = p.EmpleadoID WHERE p.ClienteID = 100 ORDER BY p.FechaPedido;",
            E23_QuienAtendioAUnCliente),
        Catalogar.Traducida(Nivel, 24, "Compras fuera de una sucursal", "COUNT · SUM · <> en un JOIN", "GroupBy(_ => 1): varios agregados en una fila",
            "SELECT COUNT(*) AS Pedidos, SUM(p.Total) AS TotalVendido FROM Pedidos p JOIN Sucursales s ON s.SucursalID = p.SucursalID WHERE s.NombreSucursal <> 'Sucursal Palermo';",
            E24_ComprasFueraDeUnaSucursal),
        Catalogar.Traducida(Nivel, 25, "Pedidos por estado", "GROUP BY · COUNT", "GroupBy + g.Key + g.Count()",
            "SELECT Estado, COUNT(*) AS Pedidos FROM Pedidos GROUP BY Estado ORDER BY Pedidos DESC;",
            E25_PedidosPorEstado),
        Catalogar.Traducida(Nivel, 26, "Ventas por sucursal", "WHERE antes de GROUP BY", "Where → GroupBy → Select anónimo → OrderBy",
            "SELECT s.NombreSucursal, COUNT(*) AS Pedidos, SUM(p.Total) AS Ventas FROM Pedidos p JOIN Sucursales s ON s.SucursalID = p.SucursalID WHERE p.Estado = 'Completado' GROUP BY s.NombreSucursal ORDER BY Ventas DESC;",
            E26_VentasPorSucursal),
        Catalogar.Traducida(Nivel, 27, "Ventas por país", "JOIN de 3 tablas · GROUP BY", "Dos saltos: p.Sucursal.Pais",
            "SELECT pa.NombrePais, COUNT(*) AS Pedidos, SUM(p.Total) AS Ventas FROM Pedidos p JOIN Sucursales s ON s.SucursalID = p.SucursalID JOIN Paises pa ON pa.PaisID = s.PaisID WHERE p.Estado <> 'Cancelado' GROUP BY pa.NombrePais ORDER BY Ventas DESC;",
            E27_VentasPorPais),
        Catalogar.Traducida(Nivel, 28, "Clientes frecuentes", "HAVING", "Where DESPUÉS de GroupBy = HAVING; clave anónima",
            "SELECT c.ClienteID, c.Nombre, c.Apellido, COUNT(*) AS Pedidos FROM Pedidos p JOIN Clientes c ON c.ClienteID = p.ClienteID GROUP BY c.ClienteID, c.Nombre, c.Apellido HAVING COUNT(*) > 4 ORDER BY Pedidos DESC, c.ClienteID;",
            E28_ClientesFrecuentes),
        Catalogar.Traducida(Nivel, 29, "Clientes sin pedidos", "LEFT JOIN … IS NULL", "join … into + DefaultIfEmpty + where p == null",
            "SELECT c.ClienteID, c.Nombre, c.Apellido, c.FechaRegistro FROM Clientes c LEFT JOIN Pedidos p ON p.ClienteID = c.ClienteID WHERE p.PedidoID IS NULL ORDER BY c.ClienteID;",
            E29_ClientesSinPedidos),
        Catalogar.Traducida(Nivel, 30, "Productos más vendidos", "SUM · TOP", "GroupBy sobre el detalle + Sum + Take",
            "SELECT TOP (10) pr.NombreProducto, SUM(d.Cantidad) AS Unidades FROM DetallePedidos d JOIN Productos pr ON pr.ProductoID = d.ProductoID GROUP BY pr.NombreProducto ORDER BY Unidades DESC;",
            E30_ProductosMasVendidos, empates: true),
        Catalogar.Traducida(Nivel, 31, "Ventas por categoría", "JOIN de 4 tablas · importe con el precio cobrado", "Sum(d.Cantidad * d.PrecioUnitario)",
            "SELECT c.NombreCategoria, SUM(d.Cantidad * d.PrecioUnitario) AS Importe FROM DetallePedidos d JOIN Pedidos pe ON pe.PedidoID = d.PedidoID JOIN Productos pr ON pr.ProductoID = d.ProductoID JOIN Categorias c ON c.CategoriaID = pr.CategoriaID WHERE pe.Estado <> 'Cancelado' GROUP BY c.NombreCategoria ORDER BY Importe DESC;",
            E31_VentasPorCategoria),
        Catalogar.Traducida(Nivel, 32, "Pedidos por mes", "GROUP BY YEAR(), MONTH()", "Clave anónima { Year, Month }",
            "SELECT YEAR(FechaPedido) AS Anio, MONTH(FechaPedido) AS Mes, COUNT(*) AS Pedidos, SUM(Total) AS Ventas FROM Pedidos WHERE FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01' GROUP BY YEAR(FechaPedido), MONTH(FechaPedido) ORDER BY Anio, Mes;",
            E32_PedidosPorMes),
        Catalogar.Traducida(Nivel, 33, "Clasificar productos por precio", "CASE · tabla derivada", "?: anidado = CASE WHEN; GroupBy por la expresión",
            "SELECT Rango, COUNT(*) AS Productos FROM (SELECT CASE WHEN Precio < 50 THEN 'Económico' WHEN Precio <= 300 THEN 'Medio' ELSE 'Premium' END AS Rango FROM Productos) t GROUP BY Rango ORDER BY Productos DESC;",
            E33_ClasificarProductosPorPrecio),
        Catalogar.Traducida(Nivel, 34, "Por encima del promedio", "Subconsulta no correlacionada", "Average() dentro del Where: una sola consulta",
            "SELECT NombreProducto, Precio FROM Productos WHERE Precio > (SELECT AVG(Precio) FROM Productos) ORDER BY Precio DESC;",
            E34_PorEncimaDelPromedio, empates: true),
        Catalogar.Traducida(Nivel, 35, "Detalle de un pedido", "JOIN · columna calculada", "Subtotal calculado en SQL",
            "SELECT pr.NombreProducto, d.Cantidad, d.PrecioUnitario, d.Cantidad * d.PrecioUnitario AS Subtotal FROM DetallePedidos d JOIN Productos pr ON pr.ProductoID = d.ProductoID WHERE d.PedidoID = 1;",
            E35_DetalleDeUnPedido, empates: true),
        Catalogar.Traducida(Nivel, 36, "Clientes que compran en el extranjero", "La misma tabla dos veces · DISTINCT", "c.Pais y p.Sucursal.Pais; SelectMany + Distinct",
            "SELECT DISTINCT c.ClienteID, c.Nombre, c.Apellido, ps.NombrePais AS PaisSucursal, s.NombreSucursal FROM Clientes c JOIN Paises pc ON pc.PaisID = c.PaisID JOIN Pedidos p ON p.ClienteID = c.ClienteID JOIN Sucursales s ON s.SucursalID = p.SucursalID JOIN Paises ps ON ps.PaisID = s.PaisID WHERE pc.NombrePais = 'Chile' AND s.PaisID <> c.PaisID ORDER BY c.ClienteID;",
            E36_ClientesQueCompranEnElExtranjero, empates: true),
        Catalogar.Traducida(Nivel, 37, "Pedidos atendidos por empleado", "LEFT JOIN · COUNT(columna)", "Count() correlacionado: 0, nunca 1",
            "SELECT e.EmpleadoID, e.Nombre, e.Apellido, e.Cargo, COUNT(p.PedidoID) AS Pedidos FROM Empleados e LEFT JOIN Pedidos p ON p.EmpleadoID = e.EmpleadoID GROUP BY e.EmpleadoID, e.Nombre, e.Apellido, e.Cargo ORDER BY Pedidos DESC, e.EmpleadoID;",
            E37_PedidosAtendidosPorEmpleado),
        Catalogar.Traducida(Nivel, 38, "Ticket promedio por tipo de cliente", "AVG · CAST · JOIN de 3 tablas", "Math.Round(g.Average(…), 2)",
            "SELECT t.NombreTipo, COUNT(*) AS Pedidos, CAST(AVG(p.Total) AS DECIMAL(12,2)) AS TicketPromedio FROM Pedidos p JOIN Clientes c ON c.ClienteID = p.ClienteID JOIN TiposCliente t ON t.TipoClienteID = c.TipoClienteID WHERE p.Estado = 'Completado' GROUP BY t.NombreTipo ORDER BY TicketPromedio DESC;",
            E38_TicketPromedioPorTipoDeCliente),
        Catalogar.Traducida(Nivel, 39, "Precio cobrado vs precio actual", "<> entre tablas · ORDER BY ABS()", "Math.Abs → ABS",
            "SELECT d.PedidoID, pr.NombreProducto, d.PrecioUnitario AS PrecioCobrado, pr.Precio AS PrecioActual, pr.Precio - d.PrecioUnitario AS Diferencia FROM DetallePedidos d JOIN Productos pr ON pr.ProductoID = d.ProductoID WHERE d.PrecioUnitario <> pr.Precio ORDER BY ABS(pr.Precio - d.PrecioUnitario) DESC;",
            E39_PrecioCobradoVsPrecioActual, empates: true),
        Catalogar.Traducida(Nivel, 40, "Del registro a la primera compra", "MIN · DATEDIFF · calidad de datos · TOP con empates", "Función propia con HasDbFunction; ThenBy para un corte determinista",
            "SELECT TOP (10) c.ClienteID, c.Nombre, c.Apellido, c.FechaRegistro, MIN(p.FechaPedido) AS PrimerPedido, DATEDIFF(DAY, c.FechaRegistro, MIN(p.FechaPedido)) AS Dias FROM Clientes c JOIN Pedidos p ON p.ClienteID = c.ClienteID GROUP BY c.ClienteID, c.Nombre, c.Apellido, c.FechaRegistro ORDER BY Dias, c.ClienteID;",
            E40_DelRegistroALaPrimeraCompra),
    ];
}
