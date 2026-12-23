using Musa.Consultas.Application.Modelo;

namespace Musa.Consultas.Application.Ejercicios;

// Las filas que devuelve cada ejercicio: records posicionales, en el mismo orden de columnas que el SELECT oficial.
// Proyectar a un record (y no traer la entidad entera) hace que EF pida SOLO esas columnas.
public sealed record PaisNombreCodigo(string NombrePais, string CodigoPais);
public sealed record ProductoCodigoNombrePrecio(string CodigoProducto, string NombreProducto, decimal Precio);
public sealed record ProductoStock(string NombreProducto, int Stock);
public sealed record ClienteRegistro(string Nombre, string Apellido, DateOnly FechaRegistro);
public sealed record PedidoFechaTotal(int PedidoId, DateTime FechaPedido, decimal Total);
public sealed record ClienteNombre(int ClienteId, string Nombre, string Apellido);
public sealed record ProductoIdNombrePrecio(int ProductoId, string NombreProducto, decimal Precio);
public sealed record PedidoFechaEstadoTotal(int PedidoId, DateTime FechaPedido, string Estado, decimal Total);
public sealed record Ciudad(string Nombre);
public sealed record EmpleadoCargo(string Nombre, string Apellido, string Cargo);
public sealed record ProductoPrecio(string NombreProducto, decimal Precio);
public sealed record ConteoNotas(int TotalPedidos, int ConNotas, int SinNotas);
public sealed record TamanoBase(int Clientes, int Productos, int Pedidos);
public sealed record EstadisticasPrecio(decimal PrecioMinimo, decimal PrecioMaximo, decimal PrecioPromedio);
public sealed record ClienteNombreCompleto(int ClienteId, string NombreCompleto, string Email);
public sealed record ValorInventario(string NombreProducto, decimal Precio, int Stock, decimal Valor);
public sealed record PedidoDelMes(int PedidoId, int ClienteId, DateTime FechaPedido, string Estado, decimal Total);
public sealed record PedidoGrande(int PedidoId, int ClienteId, DateTime FechaPedido, decimal Total);
public sealed record SucursalCiudad(int SucursalId, string NombreSucursal, string Ciudad);
public sealed record EmpleadoAntiguedad(string Nombre, string Apellido, DateOnly FechaIngreso, int Anios);

/// <summary>
/// Nivel básico · ejercicios 1 a 20 (sqlserver/Nivel Básico · 1–20). Cada método DEVUELVE una consulta sin ejecutarla.
/// </summary>
public static class NivelBasico
{
    // 1 · SELECT · ORDER BY → OrderBy + Select (proyección a un record: solo 2 columnas viajan).
    public static IQueryable<PaisNombreCodigo> E01_CatalogoDePaises(IMusaLectura db) =>
        db.Paises.OrderBy(p => p.NombrePais).Select(p => new PaisNombreCodigo(p.NombrePais, p.CodigoPais));

    // 2 · WHERE · ORDER BY DESC → Where + OrderByDescending. El orden de los operadores LINQ no es el de SQL:
    // EF arma el SELECT completo a partir del árbol, sin importar si Select va antes o después de OrderBy.
    public static IQueryable<ProductoCodigoNombrePrecio> E02_ProductosCaros(IMusaLectura db) =>
        db.Productos.Where(p => p.Precio > 500)
                    .OrderByDescending(p => p.Precio)
                    .Select(p => new ProductoCodigoNombrePrecio(p.CodigoProducto, p.NombreProducto, p.Precio));

    // 3 · TOP · ORDER BY → Take(5) después de OrderBy. Take sin OrderBy es «5 cualquiera», igual que en SQL.
    public static IQueryable<ProductoStock> E03_PocoStock(IMusaLectura db) =>
        db.Productos.OrderBy(p => p.Stock).Take(5).Select(p => new ProductoStock(p.NombreProducto, p.Stock));

    // 4 · Rangos de fechas (sargable) → >= inicio y < día siguiente, con DateOnly. Nunca p.FechaRegistro.Year == 2024:
    // EF lo traduciría a DATEPART(year, …) y la columna dentro de una función impide usar un índice.
    public static IQueryable<ClienteRegistro> E04_ClientesRegistradosEn2024(IMusaLectura db) =>
        db.Clientes.Where(c => c.FechaRegistro >= new DateOnly(2024, 1, 1) && c.FechaRegistro < new DateOnly(2025, 1, 1))
                   .OrderBy(c => c.FechaRegistro)
                   .Select(c => new ClienteRegistro(c.Nombre, c.Apellido, c.FechaRegistro));

    // 5 · WHERE con texto → == se traduce a = y hereda la intercalación de la columna (CI: no distingue mayúsculas).
    // En memoria (LINQ to Objects) "cancelado" == "Cancelado" sería false: el MISMO código, otro resultado según el proveedor.
    public static IQueryable<PedidoFechaTotal> E05_PedidosCancelados(IMusaLectura db) =>
        db.Pedidos.Where(p => p.Estado == "Cancelado")
                  .OrderByDescending(p => p.FechaPedido)
                  .Select(p => new PedidoFechaTotal(p.PedidoId, p.FechaPedido, p.Total));

    // 6 · LIKE 'R%' → StartsWith("R"), que EF traduce a LIKE N'R%' (puede usar un índice).
    public static IQueryable<ClienteNombre> E06_ApellidosConR(IMusaLectura db) =>
        db.Clientes.Where(c => c.Apellido.StartsWith("R"))
                   .OrderBy(c => c.Apellido).ThenBy(c => c.Nombre)   // ThenBy: el segundo criterio (ORDER BY a, b)
                   .Select(c => new ClienteNombre(c.ClienteId, c.Nombre, c.Apellido));

    // 7 · LIKE '%texto%' → Contains("Óleo") se traduce a LIKE N'%Óleo%'. EF.Functions.Like(p.NombreProducto, "%Óleo%")
    // es la forma explícita cuando necesitas comodines propios de SQL ('_', '[a-c]').
    public static IQueryable<ProductoIdNombrePrecio> E07_BuscarPorPalabra(IMusaLectura db) =>
        db.Productos.Where(p => p.NombreProducto.Contains("Óleo"))
                    .Select(p => new ProductoIdNombrePrecio(p.ProductoId, p.NombreProducto, p.Precio));

    // 8 · Filtro combinado con fechas CON hora → && entre condiciones; < '2024-10-01' y no <= '2024-09-30'.
    // Los valores locales (clienteId, desde, hasta) viajan como PARÁMETROS (@__clienteId_0): el plan se reutiliza.
    public static IQueryable<PedidoFechaEstadoTotal> E08_PedidosDeUnClienteEntreFechas(IMusaLectura db)
    {
        const int clienteId = 81;
        var desde = new DateTime(2024, 1, 1);
        var hasta = new DateTime(2024, 10, 1);
        return db.Pedidos.Where(p => p.ClienteId == clienteId && p.FechaPedido >= desde && p.FechaPedido < hasta)
                         .OrderBy(p => p.FechaPedido)
                         .Select(p => new PedidoFechaEstadoTotal(p.PedidoId, p.FechaPedido, p.Estado, p.Total));
    }

    // 9 · DISTINCT → Select + Distinct. OrderBy DESPUÉS de Distinct: Distinct no garantiza ningún orden.
    public static IQueryable<Ciudad> E09_CiudadesDeLosClientes(IMusaLectura db) =>
        db.Clientes.Select(c => c.Ciudad).Distinct().OrderBy(c => c).Select(c => new Ciudad(c));

    // 10 · IN → un arreglo local y .Contains(columna). EF lo manda como colección parametrizada
    // (OPENJSON o una lista de parámetros, según la versión): la consulta no cambia aunque cambien los cargos.
    public static IQueryable<EmpleadoCargo> E10_Vendedores(IMusaLectura db)
    {
        string[] cargos = ["Vendedor Senior", "Vendedor Junior"];
        return db.Empleados.Where(e => cargos.Contains(e.Cargo))
                           .OrderBy(e => e.Cargo).ThenBy(e => e.Apellido)
                           .Select(e => new EmpleadoCargo(e.Nombre, e.Apellido, e.Cargo));
    }

    // 11 · BETWEEN → >= y <= (BETWEEN incluye los dos extremos). LINQ no tiene Between: se escribe la condición.
    public static IQueryable<ProductoPrecio> E11_RangoDePrecios(IMusaLectura db) =>
        db.Productos.Where(p => p.Precio >= 50 && p.Precio <= 150)
                    .OrderBy(p => p.Precio)
                    .Select(p => new ProductoPrecio(p.NombreProducto, p.Precio));

    // 12 · IS NULL · COUNT(columna) → agrupar TODO en un solo grupo (GroupBy(_ => 1)) para contar varias cosas en
    // una consulta. Count(p => p.Notas != null) se traduce a COUNT(CASE WHEN … END). Ojo: con la tabla vacía,
    // GroupBy no devuelve ningún grupo (SQL sin GROUP BY devolvería una fila con ceros).
    public static IQueryable<ConteoNotas> E12_PedidosSinNotas(IMusaLectura db) =>
        db.Pedidos.GroupBy(_ => 1)
                  .Select(g => new ConteoNotas(g.Count(), g.Count(p => p.Notas != null), g.Count(p => p.Notas == null)));

    // 13 · Subconsultas escalares → tres Count() DENTRO de una proyección: EF los traduce a tres subconsultas en un
    // solo SELECT. Si se escribieran como tres await CountAsync(), serían tres viajes a la base.
    public static IQueryable<TamanoBase> E13_TamanoDeLaBase(IMusaLectura db)
    {
        // Capturar los IQueryable en variables locales: EF los «inlinea» como subconsultas del árbol.
        var clientes = db.Clientes;
        var productos = db.Productos;
        var pedidos = db.Pedidos;
        return db.Paises.Take(1).Select(_ => new TamanoBase(clientes.Count(), productos.Count(), pedidos.Count()));
    }

    // 14 · MIN · MAX · AVG · CAST → Min, Max y Average sobre un solo grupo; Math.Round(…, 2) se traduce a ROUND.
    public static IQueryable<EstadisticasPrecio> E14_EstadisticasDePrecios(IMusaLectura db) =>
        db.Productos.GroupBy(_ => 1)
                    .Select(g => new EstadisticasPrecio(g.Min(p => p.Precio), g.Max(p => p.Precio), Math.Round(g.Average(p => p.Precio), 2)));

    // 15 · CONCAT · alias → interpolación o + en la proyección; EF lo traduce a [Nombre] + N' ' + [Apellido].
    // El «alias» es el nombre de la propiedad del record (NombreCompleto).
    public static IQueryable<ClienteNombreCompleto> E15_NombreCompleto(IMusaLectura db) =>
        db.Clientes.OrderBy(c => c.ClienteId)
                   .Select(c => new ClienteNombreCompleto(c.ClienteId, c.Nombre + " " + c.Apellido, c.Email));

    // 16 · Columnas calculadas → la expresión p.Precio * p.Stock se repite en OrderBy y en Select: EF la calcula en SQL.
    public static IQueryable<ValorInventario> E16_ValorDelInventario(IMusaLectura db) =>
        db.Productos.OrderByDescending(p => p.Precio * p.Stock).Take(10)
                    .Select(p => new ValorInventario(p.NombreProducto, p.Precio, p.Stock, p.Precio * p.Stock));

    // 17 · Rangos de fechas → el mismo patrón del 4, con DateTime (la columna tiene hora).
    public static IQueryable<PedidoDelMes> E17_PedidosDeDiciembre2024(IMusaLectura db) =>
        db.Pedidos.Where(p => p.FechaPedido >= new DateTime(2024, 12, 1) && p.FechaPedido < new DateTime(2025, 1, 1))
                  .OrderBy(p => p.FechaPedido)
                  .Select(p => new PedidoDelMes(p.PedidoId, p.ClienteId, p.FechaPedido, p.Estado, p.Total));

    // 18 · AND → dos Where encadenados equivalen a un AND. Componer de a un filtro es la base de las consultas dinámicas.
    public static IQueryable<PedidoGrande> E18_PedidosGrandesCompletados(IMusaLectura db) =>
        db.Pedidos.Where(p => p.Estado == "Completado")
                  .Where(p => p.Total > 2000)
                  .OrderByDescending(p => p.Total)
                  .Select(p => new PedidoGrande(p.PedidoId, p.ClienteId, p.FechaPedido, p.Total));

    // 19 · <> · NOT → != se traduce a <>. Con columnas que admiten NULL, != también agrega «OR columna IS NULL»
    // (la semántica de C#); PaisID es NOT NULL, así que aquí queda un <> limpio.
    public static IQueryable<SucursalCiudad> E19_SucursalesFueraDeArgentina(IMusaLectura db) =>
        db.Sucursales.Where(s => s.PaisId != 1)
                     .OrderBy(s => s.SucursalId)
                     .Select(s => new SucursalCiudad(s.SucursalId, s.NombreSucursal, s.Ciudad));

    // 20 · DATEDIFF → DATEDIFF(YEAR, a, b) cuenta CAMBIOS de año, no años cumplidos: equivale a b.Year − a.Year.
    // e.FechaIngreso.Year se traduce a DATEPART(year, …). Alternativa explícita: EF.Functions.DateDiffYear.
    public static IQueryable<EmpleadoAntiguedad> E20_AntiguedadDeLosEmpleados(IMusaLectura db) =>
        db.Empleados.Where(e => e.FechaIngreso < new DateOnly(2021, 1, 1))
                    .OrderBy(e => e.FechaIngreso)
                    .Select(e => new EmpleadoAntiguedad(e.Nombre, e.Apellido, e.FechaIngreso, 2024 - e.FechaIngreso.Year));

    /// <summary>Los 20, con su T-SQL oficial. Es lo que recorren las pruebas y lo que expone la API.</summary>
    public static IReadOnlyList<Ejercicio> Todos { get; } =
    [
        new(1, "Básico", "Catálogo de países", "SELECT · ORDER BY", "OrderBy + Select a un record",
            "SELECT NombrePais, CodigoPais FROM Paises ORDER BY NombrePais;", E01_CatalogoDePaises),
        new(2, "Básico", "Productos caros", "WHERE · ORDER BY DESC", "Where + OrderByDescending",
            "SELECT CodigoProducto, NombreProducto, Precio FROM Productos WHERE Precio > 500 ORDER BY Precio DESC;", E02_ProductosCaros, EmpatesEnElOrden: true),
        new(3, "Básico", "Poco stock", "TOP · ORDER BY", "OrderBy + Take",
            "SELECT TOP (5) NombreProducto, Stock FROM Productos ORDER BY Stock ASC;", E03_PocoStock),
        new(4, "Básico", "Clientes registrados en 2024", "Rangos de fechas · sargabilidad", "DateOnly en un rango, sin .Year",
            "SELECT Nombre, Apellido, FechaRegistro FROM Clientes WHERE FechaRegistro >= '2024-01-01' AND FechaRegistro < '2025-01-01' ORDER BY FechaRegistro;", E04_ClientesRegistradosEn2024),
        new(5, "Básico", "Pedidos cancelados", "WHERE con texto", "== y la intercalación del proveedor",
            "SELECT PedidoID, FechaPedido, Total FROM Pedidos WHERE Estado = 'Cancelado' ORDER BY FechaPedido DESC;", E05_PedidosCancelados),
        new(6, "Básico", "Apellidos con R", "LIKE · comodín %", "StartsWith → LIKE 'R%'; ThenBy",
            "SELECT ClienteID, Nombre, Apellido FROM Clientes WHERE Apellido LIKE 'R%' ORDER BY Apellido, Nombre;", E06_ApellidosConR, EmpatesEnElOrden: true),
        new(7, "Básico", "Buscar por palabra", "LIKE '%texto%'", "Contains → LIKE '%…%'",
            "SELECT ProductoID, NombreProducto, Precio FROM Productos WHERE NombreProducto LIKE N'%Óleo%';", E07_BuscarPorPalabra, EmpatesEnElOrden: true),
        new(8, "Básico", "Pedidos de un cliente entre fechas", "Filtro combinado · fechas con hora", "Variables capturadas → parámetros SQL",
            "SELECT PedidoID, FechaPedido, Estado, Total FROM Pedidos WHERE ClienteID = 81 AND FechaPedido >= '2024-01-01' AND FechaPedido < '2024-10-01' ORDER BY FechaPedido;", E08_PedidosDeUnClienteEntreFechas),
        new(9, "Básico", "Ciudades de los clientes", "DISTINCT", "Select + Distinct + OrderBy",
            "SELECT DISTINCT Ciudad FROM Clientes ORDER BY Ciudad;", E09_CiudadesDeLosClientes),
        new(10, "Básico", "Vendedores", "IN", "arreglo.Contains(columna) → IN parametrizado",
            "SELECT Nombre, Apellido, Cargo FROM Empleados WHERE Cargo IN ('Vendedor Senior', 'Vendedor Junior') ORDER BY Cargo, Apellido;", E10_Vendedores, EmpatesEnElOrden: true),
        new(11, "Básico", "Rango de precios", "BETWEEN", ">= y <= (no hay Between en LINQ)",
            "SELECT NombreProducto, Precio FROM Productos WHERE Precio BETWEEN 50 AND 150 ORDER BY Precio;", E11_RangoDePrecios, EmpatesEnElOrden: true),
        new(12, "Básico", "Pedidos sin notas", "IS NULL · COUNT(columna)", "GroupBy(_ => 1) + Count condicional",
            "SELECT COUNT(*) AS TotalPedidos, COUNT(Notas) AS ConNotas, COUNT(*) - COUNT(Notas) AS SinNotas FROM Pedidos;", E12_PedidosSinNotas),
        new(13, "Básico", "Tamaño de la base", "Subconsultas escalares", "Count() dentro de Select → subconsultas",
            "SELECT (SELECT COUNT(*) FROM Clientes) AS Clientes, (SELECT COUNT(*) FROM Productos) AS Productos, (SELECT COUNT(*) FROM Pedidos) AS Pedidos;", E13_TamanoDeLaBase),
        new(14, "Básico", "Estadísticas de precios", "MIN · MAX · AVG · CAST", "Min, Max, Average y Math.Round",
            "SELECT MIN(Precio) AS PrecioMinimo, MAX(Precio) AS PrecioMaximo, CAST(AVG(Precio) AS DECIMAL(10,2)) AS PrecioPromedio FROM Productos;", E14_EstadisticasDePrecios),
        new(15, "Básico", "Nombre completo", "CONCAT · alias", "Concatenar en la proyección",
            "SELECT ClienteID, CONCAT(Nombre, ' ', Apellido) AS NombreCompleto, Email FROM Clientes ORDER BY ClienteID;", E15_NombreCompleto),
        new(16, "Básico", "Valor del inventario", "Columnas calculadas", "Una expresión en OrderBy y en Select",
            "SELECT TOP (10) NombreProducto, Precio, Stock, Precio * Stock AS ValorInventario FROM Productos ORDER BY ValorInventario DESC;", E16_ValorDelInventario),
        new(17, "Básico", "Pedidos de diciembre 2024", "Rangos de fechas", "DateTime en un rango",
            "SELECT PedidoID, ClienteID, FechaPedido, Estado, Total FROM Pedidos WHERE FechaPedido >= '2024-12-01' AND FechaPedido < '2025-01-01' ORDER BY FechaPedido;", E17_PedidosDeDiciembre2024),
        new(18, "Básico", "Pedidos grandes completados", "AND", "Where encadenados = AND",
            "SELECT PedidoID, ClienteID, FechaPedido, Total FROM Pedidos WHERE Estado = 'Completado' AND Total > 2000 ORDER BY Total DESC;", E18_PedidosGrandesCompletados),
        new(19, "Básico", "Sucursales fuera de Argentina", "<> · NOT", "!= → <> (y la semántica de NULL)",
            "SELECT SucursalID, NombreSucursal, Ciudad FROM Sucursales WHERE PaisID <> 1 ORDER BY SucursalID;", E19_SucursalesFueraDeArgentina),
        new(20, "Básico", "Antigüedad de los empleados", "DATEDIFF", "DateOnly.Year → DATEPART; DATEDIFF(YEAR) = b.Year − a.Year",
            "SELECT Nombre, Apellido, FechaIngreso, DATEDIFF(YEAR, FechaIngreso, '2024-12-31') AS Anios FROM Empleados WHERE FechaIngreso < '2021-01-01' ORDER BY FechaIngreso;", E20_AntiguedadDeLosEmpleados, EmpatesEnElOrden: true),
    ];
}
