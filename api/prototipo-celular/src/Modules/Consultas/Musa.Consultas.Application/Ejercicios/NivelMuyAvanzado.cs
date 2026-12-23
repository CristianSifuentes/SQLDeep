using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application.Ventanas;

namespace Musa.Consultas.Application.Ejercicios;

public sealed record DiaDeVentas(DateOnly Dia, string DiaSemana, int Pedidos, decimal Ventas);
public sealed record Racha(int ClienteId, string Nombre, string Apellido, DateOnly Desde, DateOnly Hasta, int MesesSeguidos);
public sealed record SegmentoRfm(string Segmento, int Clientes, decimal Gasto);
public sealed record Cohorte(DateOnly Inicio, int T0, int T1, int T2, int T3, int T4, int T5, int T6, int T7);
public sealed record ParDeProductos(string ProductoA, string ProductoB, int Juntos, decimal ConfianzaAB);
public sealed record Pareto(int ClientesNecesarios, int TotalClientes, decimal PctClientes);
public sealed record MedianaDeSucursal(string NombreSucursal, double Mediana, decimal Promedio);
public sealed record Anomalia(int PedidoId, int SucursalId, decimal Total, decimal Media, decimal Desviacion, decimal ZScore);
public sealed record CalidadDeSucursal(string NombreSucursal, int Pedidos, int DeOtraSucursal, decimal Pct);
public sealed record MasVendidoDePais(string NombrePais, string NombreProducto, int Unidades);
public sealed record PrimeroYUltimo(int ClienteId, string PrimerProducto, string UltimoProducto);
public sealed record Interanual(int Mes, decimal V2023, decimal V2024, decimal Diferencia, decimal? CrecimientoPct);
public sealed record ClientePerdido(int ClienteId, string Nombre, string Apellido, string Email, int Pedidos2023, DateTime UltimoPedido, decimal Ltv);
public sealed record PedidoPaginado(int PedidoId, DateTime FechaPedido, decimal Total);
public sealed record Sargabilidad(int MalaA, int BuenaA, int MalaB, int BuenaB, int MalaC, int BuenaC);
public sealed record LineaJson(string Producto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);
public sealed record KpisDelMes(int Pedidos, decimal Ventas, decimal TicketPromedio, int Clientes, int ClientesNuevos);
public sealed record SucursalDelMes(string NombreSucursal, decimal Actual, decimal Anterior, decimal? VariacionPct);
public sealed record ProductoDelMes(string NombreProducto, decimal Importe, decimal ParticipacionPct);
public sealed record ReporteMensual(int Anio, int Mes, KpisDelMes Kpis, IReadOnlyList<SucursalDelMes> TopSucursales, IReadOnlyList<ProductoDelMes> TopProductos);

// ── 98 · El documento JSON del pedido: tipos + un contexto de System.Text.Json generado en COMPILACIÓN. ──
public sealed record PedidoJson(int PedidoId, DateTime FechaPedido, string Estado, decimal Total, ClienteJson Cliente, IReadOnlyList<LineaPedidoJson> Lineas);
public sealed record ClienteJson(string Nombre, string Apellido, string Email);
public sealed record LineaPedidoJson(string Producto, int Cantidad, decimal PrecioUnitario);

/// <summary>
/// SOURCE GENERATOR de System.Text.Json: el compilador escribe el código que serializa estos tipos. Sin reflexión en
/// tiempo de ejecución: arranca más rápido, gasta menos memoria y funciona con AOT (Native AOT no permite reflexión libre).
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(PedidoJson))]
public sealed partial class MusaJson : JsonSerializerContext;

/// <summary>
/// Nivel muy avanzado · 81 a 100: análisis real de negocio. Gaps &amp; islands, RFM, cohortes, Pareto, percentiles,
/// anomalías, PIVOT dinámico, paginación keyset, sargabilidad y JSON. (El 89 parte 2, el 95 y el 99 escriben: no están aquí.)
/// </summary>
public static class NivelMuyAvanzado
{
    private const string Nivel = "Muy avanzado";
    private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-ES");

    // 81 · CTE RECURSIVA → un iterador genera los 31 días (la «tabla de números» sin tabla) y un LEFT JOIN en memoria
    // rellena los días sin ventas. DATENAME(WEEKDAY) con SET LANGUAGE Spanish = el nombre del día en la cultura es-ES.
    public static IEnumerable<DateOnly> Dias(DateOnly desde, DateOnly hasta)
    {
        for (var d = desde; d <= hasta; d = d.AddDays(1)) yield return d;
    }

    public static async Task<IReadOnlyList<DiaDeVentas>> E81_CalendarioConCteRecursiva(IMusaLectura db, CancellationToken ct)
    {
        var porDia = await db.Pedidos.Where(p => p.Estado != "Cancelado" && p.FechaPedido >= new DateTime(2024, 12, 1) && p.FechaPedido < new DateTime(2025, 1, 1))
                                     .GroupBy(p => p.FechaPedido.Date)                         // CONVERT(date, FechaPedido)
                                     .Select(g => new { Dia = g.Key, Pedidos = g.Count(), Ventas = g.Sum(p => p.Total) })
                                     .ToDictionaryAsync(x => DateOnly.FromDateTime(x.Dia), ct);
        return [.. Dias(new DateOnly(2024, 12, 1), new DateOnly(2024, 12, 31))
            .Select(d => porDia.TryGetValue(d, out var x)
                ? new DiaDeVentas(d, NombreDelDia(d), x.Pedidos, x.Ventas)
                : new DiaDeVentas(d, NombreDelDia(d), 0, 0m))];
    }

    // «domingo» → «Domingo», como lo escribe SQL Server en español. string.Create escribe directo en el búfer del string:
    // sin una copia intermedia (char.ToUpper(s[0]) + s[1..] crearía dos strings).
    private static string NombreDelDia(DateOnly d)
    {
        var nombre = Espanol.DateTimeFormat.GetDayName(d.DayOfWeek);
        return string.Create(nombre.Length, nombre, (destino, origen) =>
        {
            origen.AsSpan().CopyTo(destino);
            destino[0] = char.ToUpper(destino[0], Espanol);
        });
    }

    // 82 · GAPS & ISLANDS → si los meses son consecutivos, «número de mes − número de fila» es CONSTANTE. Cada constante
    // distinta es una isla. ConNumeroDeFila es el ROW_NUMBER; ComoSql.MesesEntre es el DATEDIFF(MONTH, '2000-01-01', Mes).
    public static async Task<IReadOnlyList<Racha>> E82_RachasDeCompra(IMusaLectura db, CancellationToken ct)
    {
        var meses = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                    .Select(p => new { p.ClienteId, p.Cliente.Nombre, p.Cliente.Apellido, p.FechaPedido.Year, p.FechaPedido.Month })
                                    .Distinct()
                                    .OrderBy(x => x.ClienteId).ThenBy(x => x.Year).ThenBy(x => x.Month)
                                    .ToListAsync(ct);
        var origen = new DateOnly(2000, 1, 1);
        return [.. meses.GroupBy(m => (m.ClienteId, m.Nombre, m.Apellido))
                        .SelectMany(cliente => cliente.Select(m => new DateOnly(m.Year, m.Month, 1))
                                                      .ConNumeroDeFila()
                                                      .GroupBy(x => ComoSql.MesesEntre(origen, x.Fila) - x.Numero)   // la isla
                                                      .Where(isla => isla.Count() >= 2)
                                                      .Select(isla => new Racha(cliente.Key.ClienteId, cliente.Key.Nombre, cliente.Key.Apellido,
                                                                                isla.Min(x => x.Fila), isla.Max(x => x.Fila), isla.Count())))
                        .OrderByDescending(r => r.MesesSeguidos).ThenBy(r => r.Desde)];
    }

    // 83 · RFM con NTILE(5) → tres NTILE y un switch de patrones que se lee como la tabla de segmentos del enunciado.
    // NTILE con empates en el orden NO es determinista (dos clientes con la misma recencia pueden caer en grupos
    // distintos entre ejecuciones). Las dos versiones desempatan por ClienteID para que el resultado sea reproducible.
    public static string SegmentoRfmDe(int r, int f, int m) => (r, f, m) switch
    {
        ( >= 4, >= 4, >= 4) => "Campeón",
        ( <= 2, >= 4, _) => "En riesgo",
        ( <= 2, <= 2, _) => "Perdido",
        ( >= 4, <= 2, _) => "Nuevo",
        _ => "Regular",
    };

    public static async Task<IReadOnlyList<SegmentoRfm>> E83_SegmentacionRfm(IMusaLectura db, CancellationToken ct)
    {
        var corte = new DateTime(2025, 1, 1);
        var bases = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                    .GroupBy(p => p.ClienteId)
                                    .Select(g => new { ClienteId = g.Key, Recencia = FuncionesSql.DiasEntre(g.Max(p => p.FechaPedido), corte),
                                                       Frecuencia = g.Count(), Monetario = g.Sum(p => p.Total) })
                                    .ToListAsync(ct);

        // Cada NTILE ordena distinto: se calcula por separado y se guarda en un diccionario por cliente.
        Dictionary<int, int> Ntile<TClave>(Func<IEnumerable<(int Id, TClave K)>, IOrderedEnumerable<(int Id, TClave K)>> ordenar, Func<int, TClave> clave) =>
            ordenar(bases.Select(b => (b.ClienteId, clave(b.ClienteId))))
                .ToList().ConNtile(5).ToDictionary(x => x.Fila.Id, x => x.Grupo);

        var porId = bases.ToDictionary(b => b.ClienteId);
        var r = Ntile(xs => xs.OrderByDescending(x => x.K).ThenBy(x => x.Id), id => porId[id].Recencia);   // menos días = mejor (grupo 5)
        var f = Ntile(xs => xs.OrderBy(x => x.K).ThenBy(x => x.Id), id => porId[id].Frecuencia);
        var m = Ntile(xs => xs.OrderBy(x => x.K).ThenBy(x => x.Id), id => porId[id].Monetario);

        return [.. bases.GroupBy(b => SegmentoRfmDe(r[b.ClienteId], f[b.ClienteId], m[b.ClienteId]))
                        .Select(g => new SegmentoRfm(g.Key, g.Count(), g.Sum(b => b.Monetario)))
                        .OrderByDescending(s => s.Gasto)];
    }

    // 84 · COHORTES + PIVOT → el trimestre de la primera compra es la cohorte; T = trimestres desde esa compra.
    // La matriz se arma con un arreglo de 8 contadores por cohorte (T0…T7).
    public static async Task<IReadOnlyList<Cohorte>> E84_AnalisisDeCohortes(IMusaLectura db, CancellationToken ct)
    {
        var pedidos = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                      .Select(p => new { p.ClienteId, p.FechaPedido })
                                      .ToListAsync(ct);
        var primera = pedidos.GroupBy(p => p.ClienteId).ToDictionary(g => g.Key, g => g.Min(p => p.FechaPedido));
        var actividad = pedidos.Select(p => (p.ClienteId,
                                             Cohorte: new DateOnly(primera[p.ClienteId].Year, (ComoSql.Trimestre(primera[p.ClienteId]) - 1) * 3 + 1, 1),
                                             T: ComoSql.TrimestresEntre(primera[p.ClienteId], p.FechaPedido)))
                               .Distinct();                                            // SELECT DISTINCT ClienteID, Cohorte, T
        return [.. actividad.GroupBy(a => a.Cohorte)
                            .OrderBy(g => g.Key)
                            .Select(g =>
                            {
                                Span<int> t = stackalloc int[8];                       // 8 contadores en la PILA: cero asignaciones
                                foreach (var a in g) if (a.T is >= 0 and <= 7) t[a.T]++;
                                return new Cohorte(g.Key, t[0], t[1], t[2], t[3], t[4], t[5], t[6], t[7]);
                            })];
    }

    // 85 · Self-join → la MISMA tabla dos veces con join … on PedidoId; b.ProductoId > a.ProductoId deja cada par una vez.
    public static IQueryable<ParDeProductos> E85_ProductosQueSeCompranJuntos(IMusaLectura db)
    {
        var pedidosPorProducto = db.DetallePedidos.GroupBy(d => d.ProductoId)
                                                  .Select(g => new { ProductoId = g.Key, Pedidos = g.Select(d => d.PedidoId).Distinct().Count() });
        var pares = from a in db.DetallePedidos
                    join b in db.DetallePedidos on a.PedidoId equals b.PedidoId
                    where b.ProductoId > a.ProductoId
                    group a by new { A = a.ProductoId, B = b.ProductoId } into g
                    select new { g.Key.A, g.Key.B, Juntos = g.Count() };
        return (from x in pares
                join ppa in pedidosPorProducto on x.A equals ppa.ProductoId
                join pa in db.Productos on x.A equals pa.ProductoId
                join pb in db.Productos on x.B equals pb.ProductoId
                let confianza = Math.Round(100m * x.Juntos / ppa.Pedidos, 1)
                orderby x.Juntos descending, confianza descending, x.A, x.B
                select new ParDeProductos(pa.NombreProducto, pb.NombreProducto, x.Juntos, confianza))
               .Take(10);
    }

    // 86 · PARETO → el acumulado (ConAcumulado) y el primer cliente que cruza el 80 %. First con predicado CORTA el
    // recorrido: como el iterador es perezoso, no se calcula el acumulado de los clientes que siguen.
    public static async Task<IReadOnlyList<Pareto>> E86_ReglaDePareto(IMusaLectura db, CancellationToken ct)
    {
        var gasto = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                    .GroupBy(p => p.ClienteId)
                                    .Select(g => new { ClienteId = g.Key, Gastado = g.Sum(p => p.Total) })
                                    .OrderByDescending(x => x.Gastado).ThenBy(x => x.ClienteId)
                                    .ToListAsync(ct);
        var total = gasto.Sum(g => g.Gastado);
        var corte = gasto.ConAcumulado(g => g.Gastado)
                         .ConNumeroDeFila()
                         .First(x => 100m * x.Fila.Acumulado / total >= 80);
        return [new Pareto(corte.Numero, gasto.Count, ComoSql.Redondear(100m * corte.Numero / gasto.Count, 2))];
    }

    // 87 · PERCENTILE_CONT → NATIVA. En SQL Server solo existe como función de ventana y EF no la traduce: SQL a mano
    // con FormattableString ({estado} viaja como @p0). Y se COMPONE: el OrderBy de LINQ envuelve el SQL como subconsulta.
    // (Ventana.PercentilContinuo hace lo mismo en memoria; las pruebas comparan las dos.)
    public static IQueryable<MedianaDeSucursal> E87_MedianaVsPromedio(IMusaLectura db)
    {
        const string excluido = "Cancelado";
        return db.Sql<MedianaDeSucursal>($"""
            SELECT DISTINCT s.NombreSucursal,
                   PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY p.Total) OVER (PARTITION BY p.SucursalID) AS Mediana,
                   CAST(AVG(p.Total) OVER (PARTITION BY p.SucursalID) AS DECIMAL(12,2)) AS Promedio
            FROM Pedidos p
            JOIN Sucursales s ON s.SucursalID = p.SucursalID
            WHERE p.Estado <> {excluido}
            """)
            .OrderByDescending(m => m.Mediana);
    }

    // 88 · AVG y STDEV por partición + z-score → HÍBRIDA. Ojo con los TIPOS: STDEV devuelve FLOAT (double) y AVG de un
    // DECIMAL devuelve DECIMAL. Mezclarlos (Total > Media + 2 * Desv) convierte todo a FLOAT, en SQL y aquí.
    public static async Task<IReadOnlyList<Anomalia>> E88_DeteccionDeAnomalias(IMusaLectura db, CancellationToken ct)
    {
        var pedidos = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                      .Select(p => new { p.PedidoId, p.SucursalId, p.Total })
                                      .ToListAsync(ct);
        return [.. pedidos.GroupBy(p => p.SucursalId)
                          .SelectMany(g =>
                          {
                              var totales = g.Select(p => p.Total).ToList();
                              var media = ComoSql.Promedio(totales);
                              var desv = totales.DesviacionMuestral();
                              return g.Where(p => desv is not null && (double)p.Total > (double)media + 2 * desv.Value)
                                      .Select(p => new Anomalia(p.PedidoId, p.SucursalId, p.Total, ComoSql.Redondear(media, 2),
                                                                ComoSql.Redondear((decimal)desv!.Value, 2),
                                                                ComoSql.Redondear((decimal)((double)(p.Total - media) / desv.Value), 2)));
                          })
                          .OrderByDescending(a => a.ZScore)];
    }

    // 89 · Calidad de datos → comparar dos FK que deberían coincidir (p.SucursalId vs p.Empleado.SucursalId).
    public static IQueryable<CalidadDeSucursal> E89_EmpleadoDeOtraSucursal(IMusaLectura db) =>
        db.Pedidos.GroupBy(p => p.Sucursal.NombreSucursal)
                  .Select(g => new { Nombre = g.Key, Pedidos = g.Count(), DeOtra = g.Count(p => p.Empleado.SucursalId != p.SucursalId) })
                  .Select(x => new { x.Nombre, x.Pedidos, x.DeOtra, Pct = Math.Round(100m * x.DeOtra / x.Pedidos, 1) })
                  .OrderByDescending(x => x.Pct).ThenBy(x => x.Nombre)
                  .Select(x => new CalidadDeSucursal(x.Nombre, x.Pedidos, x.DeOtra, x.Pct));

    // 90 · PIVOT DINÁMICO → las columnas salen de los DATOS. Un record no sirve (sus propiedades se fijan al compilar):
    // cada fila es un OrderedDictionary (.NET 9+), que conserva el orden de las columnas y se serializa como objeto JSON.
    public static async Task<IReadOnlyList<OrderedDictionary<string, object?>>> E90_PivotDinamico(IMusaLectura db, CancellationToken ct)
    {
        var celdas = await db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado")
                                            .GroupBy(d => new { d.Producto.Categoria.NombreCategoria, d.Pedido.FechaPedido.Year, d.Pedido.FechaPedido.Month })
                                            .Select(g => new { g.Key.NombreCategoria, g.Key.Year, g.Key.Month, Importe = g.Sum(d => d.Cantidad * d.PrecioUnitario) })
                                            .OrderBy(x => x.NombreCategoria)
                                            .ToListAsync(ct);
        static string Periodo(int anio, int mes) => $"{anio}-T{(mes - 1) / 3 + 1}";
        var columnas = celdas.Select(c => Periodo(c.Year, c.Month)).Distinct().Order(StringComparer.Ordinal).ToList();
        return [.. celdas.GroupBy(c => c.NombreCategoria).Select(categoria =>
        {
            var porPeriodo = categoria.GroupBy(c => Periodo(c.Year, c.Month)).ToDictionary(g => g.Key, g => g.Sum(c => c.Importe));
            var fila = new OrderedDictionary<string, object?> { ["NombreCategoria"] = categoria.Key };
            foreach (var col in columnas) fila[col] = porPeriodo.TryGetValue(col, out var v) ? v : null;   // PIVOT: NULL si no hay
            return fila;
        })];
    }

    // 91 · RANK() = 1 con empates → «igual al máximo de su grupo»: una subconsulta MAX correlacionada. Conserva a TODOS
    // los empatados (ROW_NUMBER elegiría uno al azar). TRADUCIDA, sin función de ventana.
    public static IQueryable<MasVendidoDePais> E91_MasVendidoPorPaisConEmpates(IMusaLectura db)
    {
        var ventas = db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado")
                                      .GroupBy(d => new { d.Pedido.Sucursal.Pais.NombrePais, d.Producto.NombreProducto })
                                      .Select(g => new { g.Key.NombrePais, g.Key.NombreProducto, Unidades = g.Sum(d => d.Cantidad) });
        return from v in ventas
               where v.Unidades == ventas.Where(x => x.NombrePais == v.NombrePais).Max(x => x.Unidades)
               orderby v.NombrePais, v.NombreProducto
               select new MasVendidoDePais(v.NombrePais, v.NombreProducto, v.Unidades);
    }

    // 92 · FIRST_VALUE / LAST_VALUE → dos «primero del grupo» con órdenes opuestos. La trampa del marco por defecto de
    // LAST_VALUE (que termina en la fila actual) no existe aquí: First() sobre el orden inverso es el último de verdad.
    public static IQueryable<PrimeroYUltimo> E92_PrimerYUltimoProductoDeCadaCliente(IMusaLectura db) =>
        db.DetallePedidos.GroupBy(d => d.Pedido.ClienteId)
                         .Select(g => new
                         {
                             ClienteId = g.Key,
                             Primero = g.OrderBy(d => d.Pedido.FechaPedido).ThenBy(d => d.DetalleId).Select(d => d.Producto.NombreProducto).First(),
                             Ultimo = g.OrderByDescending(d => d.Pedido.FechaPedido).ThenByDescending(d => d.DetalleId).Select(d => d.Producto.NombreProducto).First(),
                         })
                         .OrderBy(x => x.ClienteId)
                         .Select(x => new PrimeroYUltimo(x.ClienteId, x.Primero, x.Ultimo));

    // 93 · Comparación interanual → PIVOT manual (Sum condicional) y NULLIF con un ternario que devuelve decimal? null.
    public static IQueryable<Interanual> E93_ComparacionInteranual(IMusaLectura db) =>
        db.Pedidos.Where(p => p.Estado != "Cancelado")
                  .GroupBy(p => p.FechaPedido.Month)
                  .Select(g => new { Mes = g.Key,
                                     V2023 = g.Sum(p => p.FechaPedido.Year == 2023 ? p.Total : 0m),
                                     V2024 = g.Sum(p => p.FechaPedido.Year == 2024 ? p.Total : 0m) })
                  .OrderBy(x => x.Mes)
                  .Select(x => new Interanual(x.Mes, x.V2023, x.V2024, x.V2024 - x.V2023,
                                              x.V2023 == 0 ? null : Math.Round(100m * (x.V2024 - x.V2023) / x.V2023, 2)));

    // 94 · Clientes perdidos de alto valor → agregación condicional + HAVING compuesto, y luego el JOIN con Clientes.
    public static IQueryable<ClientePerdido> E94_ClientesPerdidosDeAltoValor(IMusaLectura db)
    {
        var r = db.Pedidos.Where(p => p.Estado != "Cancelado")
                          .GroupBy(p => p.ClienteId)
                          .Select(g => new { ClienteId = g.Key,
                                             Pedidos2023 = g.Count(p => p.FechaPedido >= new DateTime(2023, 1, 1) && p.FechaPedido < new DateTime(2024, 1, 1)),
                                             Ultimo = g.Max(p => p.FechaPedido),
                                             Ltv = g.Sum(p => p.Total) });
        return from x in r
               where x.Pedidos2023 >= 2 && x.Ultimo < new DateTime(2024, 7, 1)
               join c in db.Clientes on x.ClienteId equals c.ClienteId
               orderby x.Ltv descending
               select new ClientePerdido(c.ClienteId, c.Nombre, c.Apellido, c.Email, x.Pedidos2023, x.Ultimo, x.Ltv);
    }

    // 96 · Paginación → OFFSET obliga a leer y descartar; KEYSET salta directo con la clave del último visto.
    // El orden (FechaPedido DESC, PedidoID DESC) es ÚNICO: sin PedidoID, dos pedidos a la misma hora romperían el cursor.
    public static IQueryable<PedidoPaginado> PaginaConOffset(IMusaLectura db, int pagina, int tamano = 10) =>
        db.Pedidos.OrderByDescending(p => p.FechaPedido).ThenByDescending(p => p.PedidoId)
                  .Skip((pagina - 1) * tamano).Take(tamano)                              // OFFSET … FETCH
                  .Select(p => new PedidoPaginado(p.PedidoId, p.FechaPedido, p.Total));

    public static IQueryable<PedidoPaginado> PaginaConKeyset(IMusaLectura db, DateTime ultimaFecha, int ultimoId, int tamano = 10) =>
        db.Pedidos.Where(p => p.FechaPedido < ultimaFecha || (p.FechaPedido == ultimaFecha && p.PedidoId < ultimoId))
                  .OrderByDescending(p => p.FechaPedido).ThenByDescending(p => p.PedidoId)
                  .Take(tamano)
                  .Select(p => new PedidoPaginado(p.PedidoId, p.FechaPedido, p.Total));

    public static async Task<IReadOnlyList<PedidoPaginado>> E96_PaginacionOffsetVsKeyset(IMusaLectura db, CancellationToken ct)
    {
        var finDePagina2 = await PaginaConOffset(db, pagina: 20, tamano: 1).SingleAsync(ct);   // la fila 20 = el cursor
        return await PaginaConKeyset(db, finDePagina2.FechaPedido, finDePagina2.PedidoId).ToListAsync(ct);
    }

    // 97 · SARGABILIDAD → las tres «malas» envuelven la COLUMNA en una función (DATEPART, SUBSTRING, CAST); las «buenas»
    // transforman el VALOR. Mismo número, distinto plan: ToQueryString lo muestra en el Dynabook.
    public static IQueryable<Sargabilidad> E97_ReescribirConsultasNoSargables(IMusaLectura db)
    {
        var pedidos = db.Pedidos;
        var clientes = db.Clientes;
        return db.Paises.Take(1).Select(_ => new Sargabilidad(
            pedidos.Count(p => p.FechaPedido.Year == 2024 && p.FechaPedido.Month == 3),
            pedidos.Count(p => p.FechaPedido >= new DateTime(2024, 3, 1) && p.FechaPedido < new DateTime(2024, 4, 1)),
            clientes.Count(c => c.Apellido.Substring(0, 1) == "G"),
            clientes.Count(c => c.Apellido.StartsWith("G")),
            pedidos.Count(p => (int)p.Total >= 1000),
            pedidos.Count(p => p.Total >= 1000)));
    }

    // 98 · JSON de entrada y salida → FOR JSON = serializar con el contexto GENERADO (MusaJson); OPENJSON = leer con
    // Utf8JsonReader, un ref struct que recorre los BYTES UTF-8 sin crear un árbol de objetos ni un solo string intermedio.
    public static async Task<PedidoJson?> PedidoComoDocumentoAsync(IMusaLectura db, int pedidoId, CancellationToken ct) =>
        await db.Pedidos.Where(p => p.PedidoId == pedidoId)
                        .Select(p => new PedidoJson(p.PedidoId, p.FechaPedido, p.Estado, p.Total,
                                                    new ClienteJson(p.Cliente.Nombre, p.Cliente.Apellido, p.Cliente.Email),
                                                    p.Detalles.Select(d => new LineaPedidoJson(d.Producto.NombreProducto, d.Cantidad, d.PrecioUnitario)).ToList()))
                        .FirstOrDefaultAsync(ct);

    public static byte[] Serializar(PedidoJson pedido) => JsonSerializer.SerializeToUtf8Bytes(pedido, MusaJson.Default.PedidoJson);

    /// <summary>OPENJSON(@json, '$.Lineas') WITH (…): recorre el arreglo «Lineas» token por token.</summary>
    public static List<LineaJson> LeerLineas(ReadOnlySpan<byte> utf8)
    {
        var lineas = new List<LineaJson>();
        var lector = new Utf8JsonReader(utf8);
        var dentroDeLineas = false;
        string producto = "";
        int cantidad = 0;
        decimal precio = 0;
        while (lector.Read())
        {
            switch (lector.TokenType)
            {
                case JsonTokenType.PropertyName when !dentroDeLineas && lector.ValueTextEquals("Lineas"u8):   // "u8": bytes, no string
                    dentroDeLineas = true;
                    break;
                case JsonTokenType.PropertyName when dentroDeLineas:
                    var nombre = lector.ValueSpan;     // el nombre como bytes: se compara sin crear un string
                    lector.Read();
                    if (nombre.SequenceEqual("Producto"u8)) producto = lector.GetString()!;
                    else if (nombre.SequenceEqual("Cantidad"u8)) cantidad = lector.GetInt32();
                    else if (nombre.SequenceEqual("PrecioUnitario"u8)) precio = lector.GetDecimal();
                    break;
                case JsonTokenType.EndObject when dentroDeLineas && lector.CurrentDepth == 2:
                    lineas.Add(new LineaJson(producto, cantidad, precio, cantidad * precio));
                    break;
                case JsonTokenType.EndArray when dentroDeLineas:
                    return lineas;
            }
        }
        return lineas;
    }

    public static async Task<IReadOnlyList<LineaJson>> E98_JsonDeEntradaYSalida(IMusaLectura db, CancellationToken ct)
    {
        var pedido = await PedidoComoDocumentoAsync(db, 1, ct) ?? throw new InvalidOperationException("No existe el pedido 1.");
        return LeerLineas(Serializar(pedido));    // ida y vuelta: objeto → JSON (bytes) → filas
    }

    // 100 · REPORTE MENSUAL → la validación (THROW 50010) es una excepción de argumento; los tres resultados, un record.
    public static async Task<ReporteMensual> ReporteMensualAsync(IMusaLectura db, int anio, int mes, CancellationToken ct)
    {
        if (mes is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(mes), mes, "Mes inválido: debe estar entre 1 y 12.");
        var ini = new DateTime(anio, mes, 1);
        var fin = ini.AddMonths(1);
        var iniAnterior = ini.AddMonths(-1);
        var validos = db.Pedidos.Where(p => p.Estado != "Cancelado");

        // 1) KPIs: UNA consulta. La subconsulta de «clientes nuevos» (primera compra en el mes) va DENTRO del Select.
        var primeras = validos.GroupBy(p => p.ClienteId).Select(g => g.Min(p => p.FechaPedido));
        var kpis = await validos.Where(p => p.FechaPedido >= ini && p.FechaPedido < fin)
                                .GroupBy(_ => 1)
                                .Select(g => new KpisDelMes(g.Count(), g.Sum(p => p.Total), Math.Round(g.Average(p => p.Total), 2),
                                                            g.Select(p => p.ClienteId).Distinct().Count(),
                                                            primeras.Count(f => f >= ini && f < fin)))
                                .FirstOrDefaultAsync(ct) ?? new KpisDelMes(0, 0, 0, 0, 0);

        // 2) Top 3 sucursales del mes contra el mes anterior (agregación condicional sobre dos meses).
        var sucursales = await validos.Where(p => p.FechaPedido >= iniAnterior && p.FechaPedido < fin)
                                      .GroupBy(p => p.Sucursal.NombreSucursal)
                                      .Select(g => new { Nombre = g.Key,
                                                         Actual = g.Sum(p => p.FechaPedido >= ini ? p.Total : 0m),
                                                         Anterior = g.Sum(p => p.FechaPedido < ini ? p.Total : 0m) })
                                      .OrderByDescending(x => x.Actual).Take(3)
                                      .ToListAsync(ct);

        // 3) Top 5 productos: el % se calcula sobre TODOS los productos del mes, antes del Take (como SUM() OVER ()).
        var productosDelMes = db.DetallePedidos.Where(d => d.Pedido.Estado != "Cancelado" && d.Pedido.FechaPedido >= ini && d.Pedido.FechaPedido < fin)
                                               .GroupBy(d => d.Producto.NombreProducto)
                                               .Select(g => new { Nombre = g.Key, Importe = g.Sum(d => d.Cantidad * d.PrecioUnitario) });
        var productos = await productosDelMes.Select(x => new { x.Nombre, x.Importe, Pct = Math.Round(100m * x.Importe / productosDelMes.Sum(y => y.Importe), 2) })
                                             .OrderByDescending(x => x.Importe).Take(5)
                                             .ToListAsync(ct);

        return new ReporteMensual(anio, mes, kpis,
            [.. sucursales.Select(s => new SucursalDelMes(s.Nombre, s.Actual, s.Anterior, ComoSql.Porcentaje(s.Actual - s.Anterior, s.Anterior)))],
            [.. productos.Select(p => new ProductoDelMes(p.Nombre, p.Importe, p.Pct))]);
    }

    public static async Task<IReadOnlyList<KpisDelMes>> E100_ProyectoFinalReporteMensual(IMusaLectura db, CancellationToken ct) =>
        [(await ReporteMensualAsync(db, 2024, 2, ct)).Kpis];

    public static IReadOnlyList<Ejercicio> Todos { get; } =
    [
        Catalogar.Hibrida<DiaDeVentas>(Nivel, 81, "Calendario con CTE recursiva", "CTE recursiva · DATENAME · LEFT JOIN", "Un iterador de días + nombres en es-ES + string.Create",
            "SET LANGUAGE Spanish; WITH Dias AS (SELECT CAST('2024-12-01' AS DATE) AS Dia UNION ALL SELECT DATEADD(DAY, 1, Dia) FROM Dias WHERE Dia < '2024-12-31') SELECT d.Dia, DATENAME(WEEKDAY, d.Dia) AS DiaSemana, COUNT(p.PedidoID) AS Pedidos, ISNULL(SUM(p.Total), 0) AS Ventas FROM Dias d LEFT JOIN Pedidos p ON p.FechaPedido >= d.Dia AND p.FechaPedido < DATEADD(DAY, 1, d.Dia) AND p.Estado <> 'Cancelado' GROUP BY d.Dia ORDER BY d.Dia OPTION (MAXRECURSION 400);",
            E81_CalendarioConCteRecursiva),
        Catalogar.Hibrida<Racha>(Nivel, 82, "Rachas de compra (gaps & islands)", "ROW_NUMBER · DATEDIFF(MONTH) · islas", "mes − número de fila = constante por isla",
            "WITH Meses AS (SELECT DISTINCT ClienteID, DATEFROMPARTS(YEAR(FechaPedido), MONTH(FechaPedido), 1) AS Mes FROM Pedidos WHERE Estado <> 'Cancelado'), Grupos AS (SELECT ClienteID, Mes, DATEDIFF(MONTH, '2000-01-01', Mes) - ROW_NUMBER() OVER (PARTITION BY ClienteID ORDER BY Mes) AS Isla FROM Meses) SELECT g.ClienteID, c.Nombre, c.Apellido, MIN(g.Mes) AS Desde, MAX(g.Mes) AS Hasta, COUNT(*) AS MesesSeguidos FROM Grupos g JOIN Clientes c ON c.ClienteID = g.ClienteID GROUP BY g.ClienteID, c.Nombre, c.Apellido, g.Isla HAVING COUNT(*) >= 2 ORDER BY MesesSeguidos DESC, Desde;",
            E82_RachasDeCompra, empates: true),
        Catalogar.Hibrida<SegmentoRfm>(Nivel, 83, "Segmentación RFM", "NTILE(5) × 3 · CASE", "Tres ConNtile + un switch sobre la tupla (R, F, M)",
            "DECLARE @Corte DATE = '2025-01-01'; DROP TABLE IF EXISTS #RFM; WITH Base AS (SELECT ClienteID, DATEDIFF(DAY, MAX(FechaPedido), @Corte) AS Recencia, COUNT(*) AS Frecuencia, SUM(Total) AS Monetario FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY ClienteID) SELECT *, NTILE(5) OVER (ORDER BY Recencia DESC, ClienteID) AS R, NTILE(5) OVER (ORDER BY Frecuencia ASC, ClienteID) AS F, NTILE(5) OVER (ORDER BY Monetario ASC, ClienteID) AS M INTO #RFM FROM Base; SELECT Segmento, COUNT(*) AS Clientes, SUM(Monetario) AS Gasto FROM (SELECT *, CASE WHEN R >= 4 AND F >= 4 AND M >= 4 THEN 'Campeón' WHEN R <= 2 AND F >= 4 THEN 'En riesgo' WHEN R <= 2 AND F <= 2 THEN 'Perdido' WHEN R >= 4 AND F <= 2 THEN 'Nuevo' ELSE 'Regular' END AS Segmento FROM #RFM) s GROUP BY Segmento ORDER BY Gasto DESC;",
            E83_SegmentacionRfm),
        Catalogar.Hibrida<Cohorte>(Nivel, 84, "Análisis de cohortes", "DATEDIFF(QUARTER) · PIVOT (COUNT)", "Span<int> con stackalloc: 8 contadores sin asignar memoria",
            "WITH Primera AS (SELECT ClienteID, MIN(FechaPedido) AS PrimeraCompra FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY ClienteID), Actividad AS (SELECT DISTINCT p.ClienteID, DATEFROMPARTS(YEAR(pr.PrimeraCompra), (DATEPART(QUARTER, pr.PrimeraCompra) - 1) * 3 + 1, 1) AS Cohorte, DATEDIFF(QUARTER, pr.PrimeraCompra, p.FechaPedido) AS T FROM Pedidos p JOIN Primera pr ON pr.ClienteID = p.ClienteID WHERE p.Estado <> 'Cancelado') SELECT Cohorte, [0] AS T0, [1] AS T1, [2] AS T2, [3] AS T3, [4] AS T4, [5] AS T5, [6] AS T6, [7] AS T7 FROM Actividad PIVOT (COUNT(ClienteID) FOR T IN ([0],[1],[2],[3],[4],[5],[6],[7])) pv ORDER BY Cohorte;",
            E84_AnalisisDeCohortes),
        Catalogar.Traducida(Nivel, 85, "Productos que se compran juntos", "Self-join · COUNT(DISTINCT) · confianza", "join de la tabla consigo misma; let para la confianza",
            "WITH PedidosPorProducto AS (SELECT ProductoID, COUNT(DISTINCT PedidoID) AS Pedidos FROM DetallePedidos GROUP BY ProductoID), Pares AS (SELECT a.ProductoID AS A, b.ProductoID AS B, COUNT(*) AS Juntos FROM DetallePedidos a JOIN DetallePedidos b ON b.PedidoID = a.PedidoID AND b.ProductoID > a.ProductoID GROUP BY a.ProductoID, b.ProductoID) SELECT TOP (10) pa.NombreProducto AS ProductoA, pb.NombreProducto AS ProductoB, x.Juntos, CAST(100.0 * x.Juntos / ppa.Pedidos AS DECIMAL(5,1)) AS ConfianzaA_B FROM Pares x JOIN Productos pa ON pa.ProductoID = x.A JOIN Productos pb ON pb.ProductoID = x.B JOIN PedidosPorProducto ppa ON ppa.ProductoID = x.A ORDER BY x.Juntos DESC, ConfianzaA_B DESC, x.A, x.B;",
            E85_ProductosQueSeCompranJuntos),
        Catalogar.Hibrida<Pareto>(Nivel, 86, "Regla de Pareto", "SUM() OVER (ROWS UNBOUNDED) · COUNT() OVER ()", "Acumulado perezoso + First que corta el recorrido",
            "WITH Gasto AS (SELECT ClienteID, SUM(Total) AS Gastado FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY ClienteID), Acum AS (SELECT ClienteID, Gastado, ROW_NUMBER() OVER (ORDER BY Gastado DESC, ClienteID) AS Posicion, COUNT(*) OVER () AS TotalClientes, 100.0 * SUM(Gastado) OVER (ORDER BY Gastado DESC, ClienteID ROWS UNBOUNDED PRECEDING) / SUM(Gastado) OVER () AS PctAcumulado FROM Gasto) SELECT MIN(Posicion) AS ClientesNecesarios, MAX(TotalClientes) AS TotalClientes, CAST(100.0 * MIN(Posicion) / MAX(TotalClientes) AS DECIMAL(5,2)) AS PctClientes FROM Acum WHERE PctAcumulado >= 80;",
            E86_ReglaDePareto),
        Catalogar.Traducida(Nivel, 87, "Mediana vs promedio", "PERCENTILE_CONT · AVG() OVER", "SqlQuery con FormattableString (parametrizado) + OrderBy compuesto encima",
            "SELECT DISTINCT s.NombreSucursal, PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY p.Total) OVER (PARTITION BY p.SucursalID) AS Mediana, CAST(AVG(p.Total) OVER (PARTITION BY p.SucursalID) AS DECIMAL(12,2)) AS Promedio FROM Pedidos p JOIN Sucursales s ON s.SucursalID = p.SucursalID WHERE p.Estado <> 'Cancelado' ORDER BY Mediana DESC;",
            E87_MedianaVsPromedio) with { Estrategia = Estrategia.Nativa },
        Catalogar.Hibrida<Anomalia>(Nivel, 88, "Detección de anomalías", "AVG · STDEV OVER (PARTITION BY) · z-score", "Desviación muestral en double; cuidado al mezclar FLOAT y DECIMAL",
            "WITH Stats AS (SELECT PedidoID, SucursalID, Total, AVG(Total) OVER (PARTITION BY SucursalID) AS Media, STDEV(Total) OVER (PARTITION BY SucursalID) AS Desv FROM Pedidos WHERE Estado <> 'Cancelado') SELECT PedidoID, SucursalID, Total, CAST(Media AS DECIMAL(12,2)) AS Media, CAST(Desv AS DECIMAL(12,2)) AS Desviacion, CAST((Total - Media) / NULLIF(Desv, 0) AS DECIMAL(6,2)) AS ZScore FROM Stats WHERE Total > Media + 2 * Desv ORDER BY ZScore DESC;",
            E88_DeteccionDeAnomalias, empates: true),   // los pedidos 102 y 120 empatan en z = 2.29
        Catalogar.Traducida(Nivel, 89, "Calidad de datos: empleado de otra sucursal", "Agregación condicional · % · diagnóstico", "Count(p => p.Empleado.SucursalId != p.SucursalId)",
            "SELECT s.NombreSucursal, COUNT(*) AS Pedidos, SUM(CASE WHEN e.SucursalID <> p.SucursalID THEN 1 ELSE 0 END) AS DeOtraSucursal, CAST(100.0 * SUM(CASE WHEN e.SucursalID <> p.SucursalID THEN 1 ELSE 0 END) / COUNT(*) AS DECIMAL(5,1)) AS Pct FROM Pedidos p JOIN Empleados e ON e.EmpleadoID = p.EmpleadoID JOIN Sucursales s ON s.SucursalID = p.SucursalID GROUP BY s.NombreSucursal ORDER BY Pct DESC, s.NombreSucursal;",
            E89_EmpleadoDeOtraSucursal),
        Catalogar.Hibrida<OrderedDictionary<string, object?>>(Nivel, 90, "PIVOT dinámico", "STRING_AGG · QUOTENAME · sp_executesql", "Columnas que salen de los datos: OrderedDictionary por fila",
            "DECLARE @cols NVARCHAR(MAX), @sql NVARCHAR(MAX); SELECT @cols = STRING_AGG(QUOTENAME(Periodo), ', ') WITHIN GROUP (ORDER BY Periodo) FROM (SELECT DISTINCT CONCAT(YEAR(FechaPedido), '-T', DATEPART(QUARTER, FechaPedido)) AS Periodo FROM Pedidos WHERE Estado <> 'Cancelado') x; SET @sql = N'SELECT NombreCategoria, ' + @cols + N' FROM (SELECT c.NombreCategoria, CONCAT(YEAR(pe.FechaPedido), ''-T'', DATEPART(QUARTER, pe.FechaPedido)) AS Periodo, d.Cantidad * d.PrecioUnitario AS Importe FROM DetallePedidos d JOIN Pedidos pe ON pe.PedidoID = d.PedidoID JOIN Productos pr ON pr.ProductoID = d.ProductoID JOIN Categorias c ON c.CategoriaID = pr.CategoriaID WHERE pe.Estado <> ''Cancelado'') src PIVOT (SUM(Importe) FOR Periodo IN (' + @cols + N')) pv ORDER BY NombreCategoria;'; EXEC sys.sp_executesql @sql;",
            E90_PivotDinamico),
        Catalogar.Traducida(Nivel, 91, "Más vendido por país, con empates", "RANK() = 1", "«Igual al máximo de su grupo»: subconsulta MAX correlacionada",
            "WITH Ventas AS (SELECT pa.NombrePais, pr.NombreProducto, SUM(d.Cantidad) AS Unidades FROM DetallePedidos d JOIN Pedidos pe ON pe.PedidoID = d.PedidoID JOIN Sucursales s ON s.SucursalID = pe.SucursalID JOIN Paises pa ON pa.PaisID = s.PaisID JOIN Productos pr ON pr.ProductoID = d.ProductoID WHERE pe.Estado <> 'Cancelado' GROUP BY pa.NombrePais, pr.NombreProducto), Rk AS (SELECT *, RANK() OVER (PARTITION BY NombrePais ORDER BY Unidades DESC) AS Puesto FROM Ventas) SELECT NombrePais, NombreProducto, Unidades FROM Rk WHERE Puesto = 1 ORDER BY NombrePais, NombreProducto;",
            E91_MasVendidoPorPaisConEmpates),
        Catalogar.Traducida(Nivel, 92, "Primer y último producto de cada cliente", "FIRST_VALUE · LAST_VALUE · marco de ventana", "Dos First() con órdenes opuestos dentro del grupo",
            "SELECT DISTINCT p.ClienteID, FIRST_VALUE(pr.NombreProducto) OVER (PARTITION BY p.ClienteID ORDER BY p.FechaPedido, d.DetalleID ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING) AS PrimerProducto, LAST_VALUE(pr.NombreProducto) OVER (PARTITION BY p.ClienteID ORDER BY p.FechaPedido, d.DetalleID ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING) AS UltimoProducto FROM Pedidos p JOIN DetallePedidos d ON d.PedidoID = p.PedidoID JOIN Productos pr ON pr.ProductoID = d.ProductoID ORDER BY p.ClienteID;",
            E92_PrimerYUltimoProductoDeCadaCliente),
        Catalogar.Traducida(Nivel, 93, "Comparación interanual", "SUM(CASE WHEN) · NULLIF", "PIVOT manual + ternario que devuelve null",
            "WITH M AS (SELECT MONTH(FechaPedido) AS Mes, SUM(CASE WHEN YEAR(FechaPedido) = 2023 THEN Total ELSE 0 END) AS V2023, SUM(CASE WHEN YEAR(FechaPedido) = 2024 THEN Total ELSE 0 END) AS V2024 FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY MONTH(FechaPedido)) SELECT Mes, V2023, V2024, V2024 - V2023 AS Diferencia, CAST(100.0 * (V2024 - V2023) / NULLIF(V2023, 0) AS DECIMAL(8,2)) AS CrecimientoPct FROM M ORDER BY Mes;",
            E93_ComparacionInteranual),
        Catalogar.Traducida(Nivel, 94, "Clientes perdidos de alto valor", "Agregación condicional · HAVING compuesto · LTV", "Count condicional + Max + Sum en un GroupBy",
            "WITH R AS (SELECT ClienteID, SUM(CASE WHEN FechaPedido >= '2023-01-01' AND FechaPedido < '2024-01-01' THEN 1 ELSE 0 END) AS Pedidos2023, MAX(FechaPedido) AS UltimoPedido, SUM(Total) AS LTV FROM Pedidos WHERE Estado <> 'Cancelado' GROUP BY ClienteID) SELECT c.ClienteID, c.Nombre, c.Apellido, c.Email, R.Pedidos2023, R.UltimoPedido, R.LTV FROM R JOIN Clientes c ON c.ClienteID = R.ClienteID WHERE R.Pedidos2023 >= 2 AND R.UltimoPedido < '2024-07-01' ORDER BY R.LTV DESC;",
            E94_ClientesPerdidosDeAltoValor),
        Catalogar.Hibrida<PedidoPaginado>(Nivel, 96, "Paginación: OFFSET vs keyset", "OFFSET/FETCH · keyset (seek)", "Skip/Take vs Where por la clave del último visto",
            "SELECT PedidoID, FechaPedido, Total FROM Pedidos ORDER BY FechaPedido DESC, PedidoID DESC OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY;",
            E96_PaginacionOffsetVsKeyset),
        Catalogar.Traducida(Nivel, 97, "Reescribir consultas no sargables", "SARGable · funciones sobre la columna", "Mismo resultado, distinto plan: compáralo en el SQL generado",
            "SELECT (SELECT COUNT(*) FROM Pedidos WHERE YEAR(FechaPedido) = 2024 AND MONTH(FechaPedido) = 3) AS MalaA, (SELECT COUNT(*) FROM Pedidos WHERE FechaPedido >= '2024-03-01' AND FechaPedido < '2024-04-01') AS BuenaA, (SELECT COUNT(*) FROM Clientes WHERE LEFT(Apellido, 1) = 'G') AS MalaB, (SELECT COUNT(*) FROM Clientes WHERE Apellido LIKE 'G%') AS BuenaB, (SELECT COUNT(*) FROM Pedidos WHERE CAST(Total AS INT) >= 1000) AS MalaC, (SELECT COUNT(*) FROM Pedidos WHERE Total >= 1000) AS BuenaC;",
            E97_ReescribirConsultasNoSargables, enLinea: true),
        Catalogar.Hibrida<LineaJson>(Nivel, 98, "JSON de entrada y salida", "FOR JSON · OPENJSON … WITH", "JSON con source generator + Utf8JsonReader (ref struct, bytes UTF-8)",
            "DECLARE @json NVARCHAR(MAX) = (SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total, JSON_QUERY((SELECT c.Nombre, c.Apellido, c.Email FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)) AS Cliente, (SELECT pr.NombreProducto AS Producto, d.Cantidad, d.PrecioUnitario FROM DetallePedidos d JOIN Productos pr ON pr.ProductoID = d.ProductoID WHERE d.PedidoID = p.PedidoID FOR JSON PATH) AS Lineas FROM Pedidos p JOIN Clientes c ON c.ClienteID = p.ClienteID WHERE p.PedidoID = 1 FOR JSON PATH, WITHOUT_ARRAY_WRAPPER); SELECT j.Producto, j.Cantidad, j.PrecioUnitario, j.Cantidad * j.PrecioUnitario AS Subtotal FROM OPENJSON(@json, '$.Lineas') WITH (Producto NVARCHAR(120) '$.Producto', Cantidad INT '$.Cantidad', PrecioUnitario DECIMAL(10,2) '$.PrecioUnitario') j;",
            E98_JsonDeEntradaYSalida, empates: true, enLinea: true),
        Catalogar.Hibrida<KpisDelMes>(Nivel, 100, "Proyecto final: reporte mensual", "Validación · KPIs · TOP con % previo", "Tres consultas, un record; el % antes del Take",
            "DECLARE @Anio INT = 2024, @Mes INT = 2; DECLARE @Ini DATE = DATEFROMPARTS(@Anio, @Mes, 1); DECLARE @Fin DATE = DATEADD(MONTH, 1, @Ini); SELECT COUNT(*) AS Pedidos, SUM(Total) AS Ventas, CAST(AVG(Total) AS DECIMAL(12,2)) AS TicketPromedio, COUNT(DISTINCT ClienteID) AS Clientes, (SELECT COUNT(*) FROM (SELECT ClienteID FROM dbo.Pedidos WHERE Estado <> N'Cancelado' GROUP BY ClienteID HAVING MIN(FechaPedido) >= @Ini AND MIN(FechaPedido) < @Fin) n) AS ClientesNuevos FROM dbo.Pedidos WHERE Estado <> N'Cancelado' AND FechaPedido >= @Ini AND FechaPedido < @Fin;",
            E100_ProyectoFinalReporteMensual, enLinea: true),
    ];
}
