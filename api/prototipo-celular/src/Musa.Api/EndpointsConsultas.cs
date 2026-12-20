using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application;
using Musa.Consultas.Application.Conceptos;
using Musa.Consultas.Application.Ejercicios;

namespace Musa.Api;

/// <summary>Los endpoints de la célula Consultas: los ejercicios de SQL en LINQ y las lecturas que la API ya puede explotar.</summary>
internal static class EndpointsConsultas
{
    public sealed record EjercicioResumen(int Numero, string Nivel, string Titulo, string ConceptosSql, string ConceptoLinq);
    public sealed record EjercicioResultado(int Numero, string Titulo, string ConceptosSql, string ConceptoLinq,
                                            string TsqlOficial, string SqlGenerado, int Filas, IReadOnlyList<object> Resultado);

    public static void MapConsultas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/consultas").WithTags("Célula Consultas · LINQ");

        grupo.MapGet("/ejercicios", () => NivelBasico.Todos.Select(e => new EjercicioResumen(e.Numero, e.Nivel, e.Titulo, e.ConceptosSql, e.ConceptoLinq)))
             .WithSummary("Los ejercicios de sqlserver/ traducidos a LINQ (nivel básico, 1–20)");

        grupo.MapGet("/ejercicios/{numero:int}", async (int numero, IMusaLectura db, CancellationToken ct) =>
            {
                var ejercicio = NivelBasico.Todos.FirstOrDefault(e => e.Numero == numero);
                if (ejercicio is null)
                    return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Ejercicio.NoExiste",
                                           detail: $"No hay un ejercicio {numero} traducido a LINQ todavía.");
                var consulta = ejercicio.Consulta(db);            // se ARMA: todavía no toca la base
                var sql = consulta.ToQueryString();              // el SQL que EF generó a partir del árbol
                var filas = await consulta.ToListAsync(ct);      // se EJECUTA: un viaje a la base
                return Results.Ok(new EjercicioResultado(ejercicio.Numero, ejercicio.Titulo, ejercicio.ConceptosSql, ejercicio.ConceptoLinq,
                                                         ejercicio.TsqlOficial, sql, filas.Count, filas));
            })
            .WithSummary("Corre un ejercicio: devuelve el T-SQL oficial, el SQL que generó EF desde LINQ y las filas")
            .WithDescription("Prueba 4 (fechas con DateOnly), 10 (IN parametrizado), 13 (subconsultas escalares) y 20 (DATEDIFF).")
            .Produces<EjercicioResultado>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapGet("/productos", async ([AsParameters] FiltroProductos filtro, IMusaLectura db, CancellationToken ct) =>
                Results.Ok(await Dinamicas.BuscarAsync(db, filtro, ct)))
             .WithSummary("Buscador de productos con criterios opcionales y paginación (consulta dinámica)")
             .WithDescription("Ejemplos: ?texto=Óleo · ?categoriaId=1&precioMaximo=500 · ?precioMinimo=50&precioMaximo=150&pagina=2&tamano=10 · ?soloConStock=true")
             .Produces<Pagina<ProductoEnLista>>();

        grupo.MapGet("/paises-con-sucursales", async (IMusaLectura db, CancellationToken ct) =>
                Results.Ok(await Composicion.PaisesConSucursales(db).ToListAsync(ct)))
             .WithSummary("LEFT JOIN con GroupJoin + DefaultIfEmpty: los 12 países, tengan o no sucursales")
             .Produces<List<PaisConSucursales>>();

        grupo.MapGet("/mas-vendidos", async ([FromQuery] int? cuantos, IMusaLectura db, CancellationToken ct) =>
                Results.Ok(await Composicion.MasVendidos(db, Math.Clamp(cuantos ?? 5, 1, 39)).ToListAsync(ct)))
             .WithSummary("SelectMany + GroupBy: los productos más vendidos en pedidos completados")
             .Produces<List<ProductoVendido>>();
    }
}
