using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application;
using Musa.Consultas.Application.Conceptos;
using Musa.Consultas.Application.Ejercicios;
using Musa.Persistencia;

namespace Musa.Api;

/// <summary>
/// La célula Consultas: el DYNABOOK (Kay: la computadora como un cuaderno para pensar). Cada ejercicio de sqlserver/ se
/// puede CORRER y comparar: el T-SQL oficial, el SQL que salió de verdad hacia la base (electrocardiograma), el tiempo y las filas.
/// </summary>
internal static class EndpointsConsultas
{
    public sealed record EjercicioResumen(int Numero, string Nivel, string Titulo, string ConceptosSql, string ConceptoLinq, string Estrategia, bool OficialEnLinea);
    public sealed record EjercicioResultado(int Numero, string Nivel, string Titulo, string ConceptosSql, string ConceptoLinq, string Estrategia,
                                            bool OficialEnLinea, string TsqlOficial, IReadOnlyList<Latido> SqlEjecutado, double Milisegundos,
                                            int Filas, IReadOnlyList<object> Resultado);

    private static EjercicioResumen Resumir(Ejercicio e) => new(e.Numero, e.Nivel, e.Titulo, e.ConceptosSql, e.ConceptoLinq, e.Estrategia.ToString(), e.OficialEnLinea);

    public static void MapConsultas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/consultas").WithTags("Célula Consultas · Dynabook");

        grupo.MapGet("/ejercicios", ([FromQuery] string? nivel) =>
                Biblioteca.Todos.Where(e => nivel is null || e.Nivel.Equals(nivel, StringComparison.OrdinalIgnoreCase)).Select(Resumir))
             .WithSummary("Los ejercicios de LECTURA de sqlserver/ (1–69, 79–94, 96–100) con su estrategia: Traducida, Híbrida o Nativa");

        grupo.MapGet("/ejercicios/{numero:int}", async (int numero, IMusaLectura db, CancellationToken ct) =>
            {
                if (Biblioteca.Buscar(numero) is not { } ejercicio)
                    return Experimentos.Buscar(numero) is { } exp
                        ? Results.Problem(statusCode: 409, title: "Ejercicio.Escribe", detail: $"El {numero} modifica la base: es un caso de uso de la célula {exp.Celula} → {exp.Metodo} {exp.Ruta}")
                        : Results.Problem(statusCode: 404, title: "Ejercicio.NoExiste", detail: $"No hay un ejercicio {numero}.");

                using var ecg = Electrocardiograma.Grabar();          // graba los comandos de ESTE flujo asíncrono
                var inicio = Stopwatch.GetTimestamp();
                var filas = await ejercicio.EjecutarAsync(db, ct);
                var ms = Electrocardiograma.Medir(inicio);
                return Results.Ok(new EjercicioResultado(ejercicio.Numero, ejercicio.Nivel, ejercicio.Titulo, ejercicio.ConceptosSql, ejercicio.ConceptoLinq,
                                                         ejercicio.Estrategia.ToString(), ejercicio.OficialEnLinea, ejercicio.TsqlOficial,
                                                         [.. ecg.Latidos], ms, filas.Count, filas));
            })
            .WithSummary("Corre un ejercicio: T-SQL oficial, el SQL que salió de verdad, el tiempo y las filas")
            .WithDescription("Prueba 42 (EF escribe TOP(1) correlacionado), 43 (híbrida: DENSE_RANK en memoria), 87 (nativa: PERCENTILE_CONT) y 97 (sargabilidad).")
            .Produces<EjercicioResultado>();

        grupo.MapGet("/ejercicios/{numero:int}/sql", (int numero, IMusaLectura db) =>
                Biblioteca.Buscar(numero) is { Consulta: { } consulta }
                    ? Results.Text(consulta(db).ToQueryString(), "text/plain")
                    : Results.Problem(statusCode: 404, title: "Ejercicio.SinSqlUnico", detail: "Solo los ejercicios con una consulta IQueryable tienen un SQL único (las híbridas mandan varios: córrelas)."))
             .WithSummary("El SQL que EF generaría, SIN ejecutarlo (ToQueryString)");

        // ── Las «vistas», «funciones» y «procedimientos» del nivel experto, como lecturas reutilizables ──
        grupo.MapGet("/ventas-detalle", async ([FromQuery] string? categoria, [FromQuery] int? tamano, IMusaLectura db, CancellationToken ct) =>
            {
                var vista = NivelExperto.VentasDetalle(db);                             // la «vista» del ejercicio 61…
                if (categoria is not null) vista = vista.Where(v => v.Categoria == categoria); // …que se compone
                return await vista.OrderByDescending(v => v.FechaPedido).Take(Math.Clamp(tamano ?? 20, 1, 200)).ToListAsync(ct);
            })
             .WithSummary("Ejercicio 61: la vista vw_VentasDetalle como IQueryable componible (?categoria=Pintura)");
        grupo.MapGet("/clientes/{id:int}/pedidos", async (int id, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, IMusaLectura db, CancellationToken ct) =>
                await NivelExperto.PedidosCliente(db, id, desde ?? new DateOnly(2024, 1, 1), hasta ?? new DateOnly(2024, 12, 31)).ToListAsync(ct))
             .WithSummary("Ejercicio 63: la función de tabla fn_PedidosCliente (ambas fechas incluidas)");
        grupo.MapGet("/clientes/{id:int}/resumen", async (int id, IMusaLectura db, CancellationToken ct) =>
            {
                var (n, total, ultimo) = await NivelExperto.ResumenClienteAsync(db, id, ct);
                return new { NumPedidos = n, TotalGastado = total, UltimoPedido = ultimo };
            })
             .WithSummary("Ejercicio 65: los parámetros de salida como una tupla deconstruida");
        grupo.MapGet("/ventas-por-sucursal/{anio:int}", async (int anio, [FromQuery] int? sucursalId, IMusaLectura db, CancellationToken ct) =>
                await NivelExperto.VentasPorSucursal(db, anio, sucursalId).ToListAsync(ct))
             .WithSummary("Ejercicio 64: el procedimiento con parámetro opcional (?sucursalId=8)");
        grupo.MapGet("/productos/{id:int}/diagnostico", async (int id, IMusaLectura db, CancellationToken ct) =>
                new { Diagnostico = await NivelExperto.DiagnosticarProductoAsync(db, id, ct) })
             .WithSummary("Ejercicio 68: IF / ELSE como un switch de patrones (prueba 14 y 99999)");
        grupo.MapGet("/pedidos", async ([FromQuery] string? estado, [FromQuery] int? sucursalId, [FromQuery] DateOnly? desde, IMusaLectura db, CancellationToken ct) =>
                await NivelExperto.BuscarPedidos(db, estado, sucursalId, desde).ToListAsync(ct))
             .WithSummary("Ejercicio 79: búsqueda con filtros opcionales, siempre parametrizada (?estado=Enviado&desde=2024-10-01)");

        grupo.MapGet("/pedidos/pagina/{pagina:int}", async (int pagina, IMusaLectura db, CancellationToken ct) =>
                await NivelMuyAvanzado.PaginaConOffset(db, Math.Max(1, pagina)).ToListAsync(ct))
             .WithSummary("Ejercicio 96: página con OFFSET/FETCH (lee y descarta las anteriores)");
        grupo.MapGet("/pedidos/despues", async ([FromQuery] DateTime fecha, [FromQuery] int id, IMusaLectura db, CancellationToken ct) =>
                await NivelMuyAvanzado.PaginaConKeyset(db, fecha, id).ToListAsync(ct))
             .WithSummary("Ejercicio 96: la página siguiente por KEYSET (fecha e id del último visto)");
        grupo.MapGet("/pedidos/{id:int}/json", async (int id, IMusaLectura db, CancellationToken ct) =>
                await NivelMuyAvanzado.PedidoComoDocumentoAsync(db, id, ct) is { } doc
                    ? Results.Bytes(NivelMuyAvanzado.Serializar(doc), "application/json")
                    : Results.NotFound())
             .WithSummary("Ejercicio 98: el pedido como documento JSON (System.Text.Json con source generator)");
        grupo.MapGet("/reporte-mensual/{anio:int}/{mes:int}", async (int anio, int mes, IMusaLectura db, CancellationToken ct) =>
                await NivelMuyAvanzado.ReporteMensualAsync(db, anio, mes, ct))
             .WithSummary("Ejercicio 100: el reporte mensual (KPIs, top sucursales, top productos). Mes 13 → 400");

        // ── Lo que ya existía: LINQ avanzado aplicado ──
        grupo.MapGet("/productos", async ([AsParameters] FiltroProductos filtro, IMusaLectura db, CancellationToken ct) =>
                Results.Ok(await Dinamicas.BuscarAsync(db, filtro, ct)))
             .WithSummary("Buscador de productos con criterios opcionales y paginación (consulta dinámica)")
             .WithDescription("Ejemplos: ?texto=Óleo · ?categoriaId=1&precioMaximo=500 · ?precioMinimo=50&precioMaximo=150&pagina=2&tamano=10 · ?soloConStock=true")
             .Produces<Pagina<ProductoEnLista>>();
        grupo.MapGet("/paises-con-sucursales", async (IMusaLectura db, CancellationToken ct) =>
                Results.Ok(await Composicion.PaisesConSucursales(db).ToListAsync(ct)))
             .WithSummary("LEFT JOIN con GroupJoin + DefaultIfEmpty: los 12 países, tengan o no sucursales");
        grupo.MapGet("/mas-vendidos", async ([FromQuery] int? cuantos, IMusaLectura db, CancellationToken ct) =>
                Results.Ok(await Composicion.MasVendidos(db, Math.Clamp(cuantos ?? 5, 1, 39)).ToListAsync(ct)))
             .WithSummary("SelectMany + GroupBy: los productos más vendidos en pedidos completados");
    }
}
