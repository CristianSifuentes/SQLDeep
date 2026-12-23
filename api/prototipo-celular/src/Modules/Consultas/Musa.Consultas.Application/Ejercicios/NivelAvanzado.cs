using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application.Ventanas;

namespace Musa.Consultas.Application.Ejercicios;

public sealed record VentasDeSucursal(string NombreSucursal, decimal Ventas);
public sealed record PedidoMaximoDeCliente(int ClienteId, int PedidoId, DateTime FechaPedido, decimal Total);
public sealed record PuestoEnCategoria(string NombreCategoria, int Puesto, string NombreProducto, int Unidades);
public sealed record MesAcumulado(DateOnly Mes, decimal Ventas, decimal Acumulado);
public sealed record MesContraAnterior(DateOnly Mes, decimal Ventas, decimal? MesAnterior, decimal? VariacionPct);
public sealed record FrecuenciaDeCompra(int ClienteId, int Pedidos, int DiasPromedio);
public sealed record MesConPromedioMovil(DateOnly Mes, decimal Ventas, decimal PromedioMovil3M);
public sealed record ParticipacionDeCategoria(string NombreCategoria, decimal Importe, decimal Porcentaje);
public sealed record Cuartil(int Q, int Clientes, decimal Minimo, decimal Maximo);
public sealed record ClienteBasico(int ClienteId, string Nombre, string Apellido);
public sealed record ProductoId(int Id);
public sealed record Contacto(string Tipo, string Nombre, string Apellido, string Email);
public sealed record CategoriaPorAnio(string NombreCategoria, decimal Anio2023, decimal Anio2024);
public sealed record EstadosDeSucursal(string NombreSucursal, int Completado, int Enviado, int EnProceso, int Cancelado);
public sealed record FilaRollup(string Pais, string Sucursal, decimal Ventas);
public sealed record FilaGroupingSets(int? Anio, string? NombreCategoria, decimal Importe, string Nivel);
public sealed record TopDeSucursal(string NombreSucursal, string NombreProducto, int Unidades);
public sealed record ProductosEnUnaLinea(int PedidoId, int Lineas, string Productos);

/// <summary>
/// Nivel avanzado · 41 a 60: CTE, funciones de ventana, EXISTS, conjuntos, PIVOT, ROLLUP y APPLY.
///
/// La frontera de EF Core está aquí. Lo que EF SÍ traduce: CTE (variables IQueryable), EXISTS (Any), conjuntos
/// (Intersect, Except, Concat), PIVOT (Sum condicional), APPLY (SelectMany + Take), STRING_AGG (string.Join) y «el primero
/// de cada grupo» (GroupBy + First). Lo que NO: RANK, NTILE, LAG, LEAD, ventanas móviles, ROLLUP.
/// Para esos, la estrategia HÍBRIDA: SQL agrupa (pocas filas) y los operadores de <see cref="Ventana"/> terminan en memoria.
/// </summary>
public static class NivelAvanzado
{
    private const string Nivel = "Avanzado";

    // ── Piezas reutilizables: una «CTE» en C# es una variable IQueryable. Nadie la ejecuta: se INCRUSTA en cada consulta. ──

    /// <summary>Ventas mensuales sin cancelados (la CTE «Mensual» de los ejercicios 44, 45 y 47).</summary>
    private static IQueryable<MesVentas> Mensual(IMusaLectura db, DateTime? desde = null, DateTime? hasta = null)
    {
        var validos = db.Pedidos.Where(p => p.Estado != "Cancelado");
        if (desde is { } d) validos = validos.Where(p => p.FechaPedido >= d);
        if (hasta is { } h) validos = validos.Where(p => p.FechaPedido < h);
        return validos.GroupBy(p => new { p.FechaPedido.Year, p.FechaPedido.Month })
                      .Select(g => new MesVentas { Anio = g.Key.Year, Mes = g.Key.Month, Ventas = g.Sum(p => p.Total) })
                      .OrderBy(m => m.Anio).ThenBy(m => m.Mes);
    }

    // Con inicializador (no constructor) para que EF pueda ORDENAR por Anio y Mes: ve qué propiedad recibe cada valor.
    private sealed record MesVentas
    {
        public int Anio { get; init; }
        public int Mes { get; init; }
        public decimal Ventas { get; init; }
        public DateOnly Inicio => new(Anio, Mes, 1);   // calculada en C#: EF no la ve (no está en la proyección)
    }

    // 41 · CTE → una variable IQueryable usada DOS veces (el JOIN y el AVG). EF la incrusta como subconsulta en ambos lugares.
    public static IQueryable<VentasDeSucursal> E41_SucursalesSobreElPromedio(IMusaLectura db)
    {
        var ventasSucursal = db.Pedidos.Where(p => p.Estado != "Cancelado")
                                       .GroupBy(p => p.SucursalId)
                                       .Select(g => new { SucursalId = g.Key, Ventas = g.Sum(p => p.Total) });
        return from v in ventasSucursal
               where v.Ventas > ventasSucursal.Average(x => x.Ventas)
               join s in db.Sucursales on v.SucursalId equals s.SucursalId
               orderby v.Ventas descending
               select new VentasDeSucursal(s.NombreSucursal, v.Ventas);
    }

    // 42 · ROW_NUMBER() OVER (PARTITION BY …) = 1 → el patrón «el primero de cada grupo»: GroupBy + OrderBy + First.
    // EF 10 no escribe ROW_NUMBER aquí: escribe un TOP(1) CORRELACIONADO por cliente (mismo resultado, otro plan; míralo en
    // el Dynabook). Se separa en dos pasos, como la CTE oficial: «ganadores» (un PedidoID por cliente) y la consulta que los
    // usa. Encadenar OrderBy/Take directamente después del First rompe la traducción en EF 10.
    public static IQueryable<PedidoMaximoDeCliente> E42_ElPedidoMasCaroDeCadaCliente(IMusaLectura db)
    {
        var ganadores = db.Pedidos.GroupBy(p => p.ClienteId)
                                  .Select(g => g.OrderByDescending(p => p.Total).ThenBy(p => p.PedidoId).Select(p => p.PedidoId).First());
        return db.Pedidos.Where(p => ganadores.Contains(p.PedidoId))
                         .OrderByDescending(p => p.Total).Take(10)
                         .Select(p => new PedidoMaximoDeCliente(p.ClienteId, p.PedidoId, p.FechaPedido, p.Total));
    }

    // 43 · DENSE_RANK → HÍBRIDA. SQL agrupa y ORDENA (categoría, unidades desc); GroupBy de LINQ to Objects es ESTABLE
    // (respeta el orden de llegada), así que cada partición ya viene ordenada y ConDenseRank solo cuenta.
    // Se ordena en SQL y no en C# porque la intercalación de la base (CI_AS) y la de .NET no comparan igual los acentos.
    public static async Task<IReadOnlyList<PuestoEnCategoria>> E43_Top3PorCategoria(IMusaLectura db, CancellationToken ct)
    {
        var unidades = await db.DetallePedidos
            .GroupBy(d => new { d.Producto.Categoria.NombreCategoria, d.Producto.NombreProducto })
            .Select(g => new { g.Key.NombreCategoria, g.Key.NombreProducto, Unidades = g.Sum(d => d.Cantidad) })
            .OrderBy(x => x.NombreCategoria).ThenByDescending(x => x.Unidades)
            .ToListAsync(ct);

        return [.. unidades.GroupBy(x => x.NombreCategoria)
                           .SelectMany(particion => particion.ConDenseRank(x => x.Unidades))
                           .Where(x => x.Puesto <= 3)
                           .Select(x => new PuestoEnCategoria(x.Fila.NombreCategoria, x.Puesto, x.Fila.NombreProducto, x.Fila.Unidades))];
    }

    // 44 · SUM() OVER (ORDER BY … ROWS UNBOUNDED PRECEDING) → HÍBRIDA: 12 filas de SQL y un acumulado con yield return.
    public static async Task<IReadOnlyList<MesAcumulado>> E44_VentasAcumuladas2024(IMusaLectura db, CancellationToken ct)
    {
        var meses = await Mensual(db, new DateTime(2024, 1, 1), new DateTime(2025, 1, 1)).ToListAsync(ct);
        return [.. meses.ConAcumulado(m => m.Ventas).Select(x => new MesAcumulado(x.Fila.Inicio, x.Fila.Ventas, x.Acumulado))];
    }

    // 45 · LAG + NULLIF → ConAnterior (recuerda una fila) y ComoSql.Porcentaje (NULLIF: divisor 0 o NULL → null).
    public static async Task<IReadOnlyList<MesContraAnterior>> E45_CrecimientoMesAMes(IMusaLectura db, CancellationToken ct)
    {
        var meses = await Mensual(db, new DateTime(2024, 1, 1), new DateTime(2025, 1, 1)).ToListAsync(ct);
        return [.. meses.ConAnterior().Select(x => new MesContraAnterior(
            x.Actual.Inicio, x.Actual.Ventas, x.Anterior?.Ventas,
            x.Anterior is { } previo ? ComoSql.Porcentaje(x.Actual.Ventas - previo.Ventas, previo.Ventas) : null))];
    }

    // 46 · LEAD + AVG(DATEDIFF) → ConSiguiente por cliente (va un paso adelantado). AVG de enteros TRUNCA (PromedioEntero).
    public static async Task<IReadOnlyList<FrecuenciaDeCompra>> E46_FrecuenciaDeCompra(IMusaLectura db, CancellationToken ct)
    {
        var fechas = await db.Pedidos.OrderBy(p => p.ClienteId).ThenBy(p => p.FechaPedido)
                                     .Select(p => new { p.ClienteId, p.FechaPedido })
                                     .ToListAsync(ct);
        return [.. fechas.GroupBy(f => f.ClienteId)
                         .Select(g => (Cliente: g.Key, Intervalos: g.ConSiguiente()
                                                                    .Where(x => x.Siguiente is not null)
                                                                    .Select(x => ComoSql.DiasEntre(x.Actual.FechaPedido, x.Siguiente!.FechaPedido))
                                                                    .ToList()))
                         .Where(x => x.Intervalos.Count > 0)                        // WHERE ProximoPedido IS NOT NULL
                         .Select(x => new FrecuenciaDeCompra(x.Cliente, x.Intervalos.Count + 1, ComoSql.PromedioEntero(x.Intervalos)))
                         .OrderBy(x => x.DiasPromedio).ThenBy(x => x.ClienteId)
                         .Take(10)];
    }

    // 47 · AVG() OVER (ROWS BETWEEN 2 PRECEDING AND CURRENT ROW) → un búfer circular de 3 posiciones.
    public static async Task<IReadOnlyList<MesConPromedioMovil>> E47_PromedioMovilDe3Meses(IMusaLectura db, CancellationToken ct)
    {
        var meses = await Mensual(db).ToListAsync(ct);
        return [.. meses.ConPromedioMovil(m => m.Ventas, filas: 3)
                        .Select(x => new MesConPromedioMovil(x.Fila.Inicio, x.Fila.Ventas, ComoSql.Redondear(x.Promedio, 2)))];
    }

    // 48 · SUM() OVER () → TRADUCIDA: el total general es una subconsulta escalar sobre la misma «CTE».
    // OVER () no colapsa filas: cada fila ve el total. Una subconsulta escalar hace lo mismo.
    public static IQueryable<ParticipacionDeCategoria> E48_ParticipacionPorCategoria(IMusaLectura db)
    {
        var ventas = db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado")
                                      .GroupBy(d => d.Producto.Categoria.NombreCategoria)
                                      .Select(g => new { Nombre = g.Key, Importe = g.Sum(d => d.Cantidad * d.PrecioUnitario) });
        return ventas.Select(v => new { v.Nombre, v.Importe, Pct = Math.Round(100m * v.Importe / ventas.Sum(x => x.Importe), 2) })
                     .OrderByDescending(x => x.Importe)
                     .Select(x => new ParticipacionDeCategoria(x.Nombre, x.Importe, x.Pct));
    }

    // 49 · NTILE(4) → necesita saber cuántas filas hay antes de repartir: ConNtile recibe una LISTA (IReadOnlyList).
    public static async Task<IReadOnlyList<Cuartil>> E49_CuartilesDeClientes(IMusaLectura db, CancellationToken ct)
    {
        var gasto = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                    .GroupBy(p => p.ClienteId)
                                    .Select(g => g.Sum(p => p.Total))
                                    .OrderByDescending(total => total)
                                    .ToListAsync(ct);
        return [.. gasto.ConNtile(4)
                        .GroupBy(x => x.Grupo)
                        .Select(g => new Cuartil(g.Key, g.Count(), g.Min(x => x.Fila), g.Max(x => x.Fila)))];
    }

    // Reutilizable: «el cliente compró algo de esta categoría». Una Expression puede componerse dentro de otros Where.
    private static IQueryable<Modelo.Cliente> QueCompraron(IQueryable<Modelo.Cliente> clientes, string categoria) =>
        clientes.Where(c => c.Pedidos.Any(p => p.Detalles.Any(d => d.Producto.Categoria.NombreCategoria == categoria)));

    // 50 · EXISTS correlacionado → Any() anidado. No duplica clientes (un JOIN directo obligaría a DISTINCT).
    public static IQueryable<ClienteBasico> E50_CompradoresDePintura(IMusaLectura db) =>
        QueCompraron(db.Clientes, "Pintura").OrderBy(c => c.ClienteId)
                                            .Select(c => new ClienteBasico(c.ClienteId, c.Nombre, c.Apellido));

    // 51 · EXISTS + NOT EXISTS → Any() && !Any(). «Nunca» se escribe con NOT EXISTS: es inmune a los NULL (NOT IN no).
    public static IQueryable<ClienteBasico> E51_PinturaSiLibrosNo(IMusaLectura db) =>
        QueCompraron(db.Clientes, "Pintura")
            .Where(c => !c.Pedidos.Any(p => p.Detalles.Any(d => d.Producto.Categoria.NombreCategoria == "Libros de Arte")))
            .OrderBy(c => c.ClienteId)
            .Select(c => new ClienteBasico(c.ClienteId, c.Nombre, c.Apellido));

    private static IQueryable<int> ProductosVendidosEn(IMusaLectura db, int anio) =>
        db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado"
                                  && d.Pedido.FechaPedido >= new DateTime(anio, 1, 1) && d.Pedido.FechaPedido < new DateTime(anio + 1, 1, 1))
                         .Select(d => d.ProductoId);

    // 52 · INTERSECT → Intersect (sin duplicados, como en SQL). El OrderBy va al final, igual que el ORDER BY.
    public static IQueryable<ProductoId> E52_VendidosEnAmbosAnios(IMusaLectura db) =>
        ProductosVendidosEn(db, 2023).Intersect(ProductosVendidosEn(db, 2024))
                                     .OrderBy(id => id)
                                     .Select(id => new ProductoId(id));

    // 53 · EXCEPT → Except. El orden importa: 2023 EXCEPT 2024 = los que se fueron; al revés, los nuevos.
    public static IQueryable<ClienteBasico> E53_ClientesQueDejaronDeComprar(IMusaLectura db)
    {
        IQueryable<int> ClientesDe(int anio) =>
            db.Pedidos.Where(p => p.FechaPedido >= new DateTime(anio, 1, 1) && p.FechaPedido < new DateTime(anio + 1, 1, 1))
                      .Select(p => p.ClienteId);
        var perdidos = ClientesDe(2023).Except(ClientesDe(2024));
        return from id in perdidos
               join c in db.Clientes on id equals c.ClienteId
               orderby c.ClienteId
               select new ClienteBasico(c.ClienteId, c.Nombre, c.Apellido);
    }

    // 54 · UNION ALL → Concat (Union sería UNION: quita duplicados con un ordenamiento extra). Los dos lados proyectan el
    // MISMO tipo anónimo; el record se construye al final para que EF pueda ordenar por sus miembros.
    public static IQueryable<Contacto> E54_DirectorioDeContactos(IMusaLectura db) =>
        db.Clientes.Select(c => new { Tipo = "Cliente", c.Nombre, c.Apellido, c.Email })
                   .Concat(db.Empleados.Select(e => new { Tipo = "Empleado", e.Nombre, e.Apellido, e.Email }))
                   .OrderBy(x => x.Apellido).ThenBy(x => x.Nombre)
                   .Select(x => new Contacto(x.Tipo, x.Nombre, x.Apellido, x.Email));

    // 55 · PIVOT (SUM) → el «PIVOT manual»: Sum(año == 2023 ? importe : 0) es SUM(CASE WHEN … END).
    public static IQueryable<CategoriaPorAnio> E55_MatrizCategoriaAnio(IMusaLectura db) =>
        db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado")
                         .Select(d => new { d.Producto.Categoria.NombreCategoria, d.Pedido.FechaPedido.Year, Importe = d.Cantidad * d.PrecioUnitario })
                         .GroupBy(x => x.NombreCategoria)
                         .Select(g => new { Nombre = g.Key,
                                            A2023 = g.Sum(x => x.Year == 2023 ? x.Importe : 0m),
                                            A2024 = g.Sum(x => x.Year == 2024 ? x.Importe : 0m) })
                         .OrderBy(x => x.Nombre)
                         .Select(x => new CategoriaPorAnio(x.Nombre, x.A2023, x.A2024));

    // 56 · PIVOT (COUNT) → Count(condición) = COUNT(CASE WHEN … THEN 1 END). Da 0 (no NULL) si no hay pedidos.
    public static IQueryable<EstadosDeSucursal> E56_PedidosPorSucursalYEstado(IMusaLectura db) =>
        db.Pedidos.GroupBy(p => p.Sucursal.NombreSucursal)
                  .Select(g => new { Nombre = g.Key,
                                     Completado = g.Count(p => p.Estado == "Completado"), Enviado = g.Count(p => p.Estado == "Enviado"),
                                     EnProceso = g.Count(p => p.Estado == "En proceso"), Cancelado = g.Count(p => p.Estado == "Cancelado") })
                  .OrderBy(x => x.Nombre)
                  .Select(x => new EstadosDeSucursal(x.Nombre, x.Completado, x.Enviado, x.EnProceso, x.Cancelado));

    // 57 · ROLLUP + GROUPING() → HÍBRIDA. SQL agrupa por (país, sucursal) y ordena; C# arma los subtotales en una pasada:
    // por cada país, sus sucursales y luego su «Subtotal país»; al final el TOTAL GENERAL. Es lo que ROLLUP hace por dentro.
    public static async Task<IReadOnlyList<FilaRollup>> E57_SubtotalesPorPaisYSucursal(IMusaLectura db, CancellationToken ct)
    {
        var detalle = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                      .GroupBy(p => new { p.Sucursal.Pais.NombrePais, p.Sucursal.NombreSucursal })
                                      .Select(g => new { g.Key.NombrePais, g.Key.NombreSucursal, Ventas = g.Sum(p => p.Total) })
                                      .OrderBy(x => x.NombrePais).ThenBy(x => x.NombreSucursal)
                                      .ToListAsync(ct);
        return [.. Rollup()];

        IEnumerable<FilaRollup> Rollup()
        {
            foreach (var pais in detalle.GroupBy(x => x.NombrePais))
            {
                foreach (var s in pais) yield return new FilaRollup(pais.Key, s.NombreSucursal, s.Ventas);
                yield return new FilaRollup(pais.Key, "Subtotal país", pais.Sum(s => s.Ventas));
            }
            yield return new FilaRollup("TOTAL GENERAL", "", detalle.Sum(s => s.Ventas));
        }
    }

    // 58 · GROUPING SETS + GROUPING_ID → HÍBRIDA: con el detalle (año, categoría) se arman los tres niveles pedidos y NADA
    // más (CUBE agregaría año × categoría). El orden de los niveles es el de GROUPING_ID: 1 = por año, 2 = por categoría, 3 = total.
    public static async Task<IReadOnlyList<FilaGroupingSets>> E58_VariosAgrupamientosEnUno(IMusaLectura db, CancellationToken ct)
    {
        var detalle = await db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado")
                                             .GroupBy(d => new { d.Pedido.FechaPedido.Year, d.Producto.Categoria.NombreCategoria })
                                             .Select(g => new { g.Key.Year, g.Key.NombreCategoria, Importe = g.Sum(d => d.Cantidad * d.PrecioUnitario) })
                                             .OrderBy(x => x.NombreCategoria)
                                             .ToListAsync(ct);
        return
        [
            .. detalle.GroupBy(x => x.Year).OrderBy(g => g.Key).Select(g => new FilaGroupingSets(g.Key, null, g.Sum(x => x.Importe), "Por año")),
            .. detalle.GroupBy(x => x.NombreCategoria).Select(g => new FilaGroupingSets(null, g.Key, g.Sum(x => x.Importe), "Por categoría")),
            new FilaGroupingSets(null, null, detalle.Sum(x => x.Importe), "Total"),
        ];
    }

    // 59 · CROSS APPLY + TOP por grupo → un SelectMany cuya subconsulta usa la fila de afuera (s.SucursalId) y termina en Take.
    // EF lo escribe como CROSS APPLY (OUTER APPLY si se agrega DefaultIfEmpty).
    public static IQueryable<TopDeSucursal> E59_Top2ProductosPorSucursal(IMusaLectura db) =>
        from s in db.Sucursales
        from t in db.Pedidos.Where(p => p.SucursalId == s.SucursalId && p.Estado != "Cancelado")
                            .SelectMany(p => p.Detalles)
                            .GroupBy(d => d.Producto.NombreProducto)
                            .Select(g => new { Nombre = g.Key, Unidades = g.Sum(d => d.Cantidad) })
                            .OrderByDescending(x => x.Unidades).ThenBy(x => x.Nombre)
                            .Take(2)
        orderby s.SucursalId, t.Unidades descending
        select new TopDeSucursal(s.NombreSucursal, t.Nombre, t.Unidades);

    // 60 · STRING_AGG … WITHIN GROUP (ORDER BY) → string.Join(", ", g.OrderBy(…).Select(…)) dentro de un GroupBy.
    public static IQueryable<ProductosEnUnaLinea> E60_ProductosDeCadaPedidoEnUnaLinea(IMusaLectura db) =>
        db.DetallePedidos.GroupBy(d => d.PedidoId)
                         .OrderBy(g => g.Key).Take(10)
                         .Select(g => new ProductosEnUnaLinea(g.Key, g.Count(),
                                         string.Join(", ", g.OrderBy(d => d.Producto.NombreProducto).Select(d => d.Producto.NombreProducto))));

    private const string Mensual2024 =
        "WITH Mensual AS (SELECT DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1) AS Mes, SUM(Total) AS Ventas FROM Pedidos WHERE Estado <> 'Cancelado' AND FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01' GROUP BY DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1)) ";

    private const string ConDetalle =
        "FROM DetallePedidos d JOIN Pedidos pe ON pe.PedidoID = d.PedidoID JOIN Productos pr ON pr.ProductoID = d.ProductoID JOIN Categorias c ON c.CategoriaID = pr.CategoriaID WHERE pe.Estado <> 'Cancelado'";

    private const string ExisteCategoria =
        "SELECT 1 FROM Pedidos p JOIN DetallePedidos d ON d.PedidoID = p.PedidoID JOIN Productos pr ON pr.ProductoID = d.ProductoID JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID WHERE p.ClienteID = c.ClienteID AND ca.NombreCategoria = ";

    public static IReadOnlyList<Ejercicio> Todos { get; } =
    [
        Catalogar.Traducida(Nivel, 41, "Sucursales sobre el promedio", "CTE (WITH)", "Una variable IQueryable usada dos veces",
            "WITH VentasSucursal AS (SELECT SucursalID, SUM(Total) AS Ventas FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY SucursalID) SELECT s.NombreSucursal, v.Ventas FROM VentasSucursal v JOIN Sucursales s ON s.SucursalID = v.SucursalID WHERE v.Ventas > (SELECT AVG(Ventas) FROM VentasSucursal) ORDER BY v.Ventas DESC;",
            E41_SucursalesSobreElPromedio),
        Catalogar.Traducida(Nivel, 42, "El pedido más caro de cada cliente", "ROW_NUMBER · PARTITION BY", "GroupBy + OrderBy + First → EF escribe un TOP(1) correlacionado",
            "WITH Ranking AS (SELECT ClienteID, PedidoID, FechaPedido, Total, ROW_NUMBER() OVER (PARTITION BY ClienteID ORDER BY Total DESC, PedidoID) AS rn FROM Pedidos) SELECT TOP (10) ClienteID, PedidoID, FechaPedido, Total FROM Ranking WHERE rn = 1 ORDER BY Total DESC;",
            E42_ElPedidoMasCaroDeCadaCliente),
        Catalogar.Hibrida<PuestoEnCategoria>(Nivel, 43, "Top 3 por categoría", "DENSE_RANK vs RANK vs ROW_NUMBER", "SQL ordena; GroupBy estable + ConDenseRank en memoria",
            "WITH Unidades AS (SELECT c.NombreCategoria, pr.NombreProducto, SUM(d.Cantidad) AS Unidades FROM DetallePedidos d JOIN Productos pr ON pr.ProductoID = d.ProductoID JOIN Categorias c ON c.CategoriaID = pr.CategoriaID GROUP BY c.NombreCategoria, pr.NombreProducto), Rk AS (SELECT *, DENSE_RANK() OVER (PARTITION BY NombreCategoria ORDER BY Unidades DESC) AS Puesto FROM Unidades) SELECT NombreCategoria, Puesto, NombreProducto, Unidades FROM Rk WHERE Puesto <= 3 ORDER BY NombreCategoria, Puesto;",
            E43_Top3PorCategoria, empates: true),
        Catalogar.Hibrida<MesAcumulado>(Nivel, 44, "Ventas acumuladas 2024", "SUM() OVER (ORDER BY) · running total", "12 filas de SQL + ConAcumulado (yield return)",
            Mensual2024 + "SELECT Mes, Ventas, SUM(Ventas) OVER (ORDER BY Mes ROWS UNBOUNDED PRECEDING) AS Acumulado FROM Mensual ORDER BY Mes;",
            E44_VentasAcumuladas2024),
        Catalogar.Hibrida<MesContraAnterior>(Nivel, 45, "Crecimiento mes a mes", "LAG · NULLIF", "ConAnterior + decimal? para el NULL",
            Mensual2024 + "SELECT Mes, Ventas, LAG(Ventas) OVER (ORDER BY Mes) AS MesAnterior, CAST(100.0 * (Ventas - LAG(Ventas) OVER (ORDER BY Mes)) / NULLIF(LAG(Ventas) OVER (ORDER BY Mes), 0) AS DECIMAL(8,2)) AS VariacionPct FROM Mensual ORDER BY Mes;",
            E45_CrecimientoMesAMes),
        Catalogar.Hibrida<FrecuenciaDeCompra>(Nivel, 46, "Frecuencia de compra", "LEAD · PARTITION BY · AVG entero", "ConSiguiente (un paso adelantado) + AVG que trunca",
            "WITH Siguiente AS (SELECT ClienteID, FechaPedido, LEAD(FechaPedido) OVER (PARTITION BY ClienteID ORDER BY FechaPedido) AS ProximoPedido FROM Pedidos) SELECT TOP (10) ClienteID, COUNT(*) + 1 AS Pedidos, AVG(DATEDIFF(DAY, FechaPedido, ProximoPedido)) AS DiasPromedio FROM Siguiente WHERE ProximoPedido IS NOT NULL GROUP BY ClienteID ORDER BY DiasPromedio, ClienteID;",
            E46_FrecuenciaDeCompra),
        Catalogar.Hibrida<MesConPromedioMovil>(Nivel, 47, "Promedio móvil de 3 meses", "AVG() OVER · ROWS BETWEEN", "Búfer circular: suma el que entra, resta el que sale",
            "WITH Mensual AS (SELECT DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1) AS Mes, SUM(Total) AS Ventas FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1)) SELECT Mes, Ventas, CAST(AVG(Ventas) OVER (ORDER BY Mes ROWS BETWEEN 2 PRECEDING AND CURRENT ROW) AS DECIMAL(12,2)) AS PromedioMovil3M FROM Mensual ORDER BY Mes;",
            E47_PromedioMovilDe3Meses),
        Catalogar.Traducida(Nivel, 48, "Participación por categoría", "SUM() OVER () · % del total", "Subconsulta escalar sobre la misma «CTE»",
            "WITH Ventas AS (SELECT c.NombreCategoria, SUM(d.Cantidad * d.PrecioUnitario) AS Importe " + ConDetalle + " GROUP BY c.NombreCategoria) SELECT NombreCategoria, Importe, CAST(100.0 * Importe / SUM(Importe) OVER () AS DECIMAL(5,2)) AS Porcentaje FROM Ventas ORDER BY Importe DESC;",
            E48_ParticipacionPorCategoria),
        Catalogar.Hibrida<Cuartil>(Nivel, 49, "Cuartiles de clientes", "NTILE", "ConNtile sobre una lista (necesita el total de filas)",
            "WITH Gasto AS (SELECT ClienteID, SUM(Total) AS Gastado FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY ClienteID), Cuartil AS (SELECT *, NTILE(4) OVER (ORDER BY Gastado DESC) AS Q FROM Gasto) SELECT Q, COUNT(*) AS Clientes, MIN(Gastado) AS Minimo, MAX(Gastado) AS Maximo FROM Cuartil GROUP BY Q ORDER BY Q;",
            E49_CuartilesDeClientes),
        Catalogar.Traducida(Nivel, 50, "Compradores de Pintura", "EXISTS correlacionado", "Any() anidado",
            "SELECT c.ClienteID, c.Nombre, c.Apellido FROM Clientes c WHERE EXISTS (" + ExisteCategoria + "N'Pintura') ORDER BY c.ClienteID;",
            E50_CompradoresDePintura),
        Catalogar.Traducida(Nivel, 51, "Pintura sí, Libros no", "EXISTS + NOT EXISTS", "Any() && !Any()",
            "SELECT c.ClienteID, c.Nombre, c.Apellido FROM Clientes c WHERE EXISTS (" + ExisteCategoria + "N'Pintura') AND NOT EXISTS (" + ExisteCategoria + "N'Libros de Arte') ORDER BY c.ClienteID;",
            E51_PinturaSiLibrosNo),
        Catalogar.Traducida(Nivel, 52, "Vendidos en ambos años", "INTERSECT", "Intersect + OrderBy al final",
            "SELECT d.ProductoID FROM DetallePedidos d JOIN Pedidos p ON p.PedidoID = d.PedidoID WHERE p.Estado <> 'Cancelado' AND p.FechaPedido >= '2023-01-01' AND p.FechaPedido < '2024-01-01' INTERSECT SELECT d.ProductoID FROM DetallePedidos d JOIN Pedidos p ON p.PedidoID = d.PedidoID WHERE p.Estado <> 'Cancelado' AND p.FechaPedido >= '2024-01-01' AND p.FechaPedido < '2025-01-01' ORDER BY ProductoID;",
            E52_VendidosEnAmbosAnios),
        Catalogar.Traducida(Nivel, 53, "Clientes que dejaron de comprar", "EXCEPT", "Except (el orden importa) + join",
            "WITH Perdidos AS (SELECT ClienteID FROM Pedidos WHERE FechaPedido >= '2023-01-01' AND FechaPedido < '2024-01-01' EXCEPT SELECT ClienteID FROM Pedidos WHERE FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01') SELECT c.ClienteID, c.Nombre, c.Apellido FROM Perdidos x JOIN Clientes c ON c.ClienteID = x.ClienteID ORDER BY c.ClienteID;",
            E53_ClientesQueDejaronDeComprar),
        Catalogar.Traducida(Nivel, 54, "Directorio de contactos", "UNION vs UNION ALL", "Concat (UNION ALL) con el mismo tipo anónimo",
            "SELECT 'Cliente' AS Tipo, Nombre, Apellido, Email FROM Clientes UNION ALL SELECT 'Empleado', Nombre, Apellido, Email FROM Empleados ORDER BY Apellido, Nombre;",
            E54_DirectorioDeContactos, empates: true),
        Catalogar.Traducida(Nivel, 55, "Matriz categoría × año", "PIVOT (SUM)", "Sum(condición ? importe : 0) = PIVOT manual",
            "SELECT NombreCategoria, ISNULL([2023], 0) AS [2023], ISNULL([2024], 0) AS [2024] FROM (SELECT c.NombreCategoria, YEAR(pe.FechaPedido) AS Anio, d.Cantidad * d.PrecioUnitario AS Importe " + ConDetalle + ") src PIVOT (SUM(Importe) FOR Anio IN ([2023], [2024])) pv ORDER BY NombreCategoria;",
            E55_MatrizCategoriaAnio),
        Catalogar.Traducida(Nivel, 56, "Pedidos por sucursal y estado", "PIVOT (COUNT)", "Count(condición) por columna",
            "SELECT NombreSucursal, [Completado], [Enviado], [En proceso], [Cancelado] FROM (SELECT s.NombreSucursal, p.Estado, p.PedidoID FROM Pedidos p JOIN Sucursales s ON s.SucursalID = p.SucursalID) src PIVOT (COUNT(PedidoID) FOR Estado IN ([Completado], [Enviado], [En proceso], [Cancelado])) pv ORDER BY NombreSucursal;",
            E56_PedidosPorSucursalYEstado),
        Catalogar.Hibrida<FilaRollup>(Nivel, 57, "Subtotales por país y sucursal", "ROLLUP · GROUPING()", "Un iterador que emite detalle, subtotal y total",
            "SELECT CASE WHEN GROUPING(pa.NombrePais) = 1 THEN 'TOTAL GENERAL' ELSE pa.NombrePais END AS Pais, CASE WHEN GROUPING(pa.NombrePais) = 1 THEN '' WHEN GROUPING(s.NombreSucursal) = 1 THEN 'Subtotal país' ELSE s.NombreSucursal END AS Sucursal, SUM(p.Total) AS Ventas FROM Pedidos p JOIN Sucursales s ON s.SucursalID = p.SucursalID JOIN Paises pa ON pa.PaisID = s.PaisID WHERE p.Estado <> 'Cancelado' GROUP BY ROLLUP (pa.NombrePais, s.NombreSucursal) ORDER BY GROUPING(pa.NombrePais), pa.NombrePais, GROUPING(s.NombreSucursal), s.NombreSucursal;",
            E57_SubtotalesPorPaisYSucursal),
        Catalogar.Hibrida<FilaGroupingSets>(Nivel, 58, "Varios agrupamientos en uno", "GROUPING SETS · GROUPING_ID", "Tres GroupBy en memoria sobre el mismo detalle",
            "SELECT YEAR(pe.FechaPedido) AS Anio, c.NombreCategoria, SUM(d.Cantidad * d.PrecioUnitario) AS Importe, CASE GROUPING_ID(YEAR(pe.FechaPedido), c.NombreCategoria) WHEN 1 THEN 'Por año' WHEN 2 THEN 'Por categoría' WHEN 3 THEN 'Total' END AS Nivel " + ConDetalle + " GROUP BY GROUPING SETS ((YEAR(pe.FechaPedido)), (c.NombreCategoria), ()) ORDER BY GROUPING_ID(YEAR(pe.FechaPedido), c.NombreCategoria), Anio, c.NombreCategoria;",
            E58_VariosAgrupamientosEnUno),
        Catalogar.Traducida(Nivel, 59, "Top 2 productos por sucursal", "CROSS APPLY · TOP por grupo", "SelectMany con una subconsulta correlacionada + Take",
            "SELECT s.NombreSucursal, t.NombreProducto, t.Unidades FROM Sucursales s CROSS APPLY (SELECT TOP (2) pr.NombreProducto, SUM(d.Cantidad) AS Unidades FROM Pedidos p JOIN DetallePedidos d ON d.PedidoID = p.PedidoID JOIN Productos pr ON pr.ProductoID = d.ProductoID WHERE p.SucursalID = s.SucursalID AND p.Estado <> 'Cancelado' GROUP BY pr.NombreProducto ORDER BY Unidades DESC, pr.NombreProducto) t ORDER BY s.SucursalID, t.Unidades DESC;",
            E59_Top2ProductosPorSucursal, empates: true),
        Catalogar.Traducida(Nivel, 60, "Productos de cada pedido en una línea", "STRING_AGG · WITHIN GROUP", "string.Join sobre el grupo ordenado",
            "SELECT TOP (10) p.PedidoID, COUNT(*) AS Lineas, STRING_AGG(pr.NombreProducto, ', ') WITHIN GROUP (ORDER BY pr.NombreProducto) AS Productos FROM Pedidos p JOIN DetallePedidos d ON d.PedidoID = p.PedidoID JOIN Productos pr ON pr.ProductoID = d.ProductoID GROUP BY p.PedidoID ORDER BY p.PedidoID;",
            E60_ProductosDeCadaPedidoEnUnaLinea),
    ];
}
