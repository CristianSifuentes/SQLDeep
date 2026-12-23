using Microsoft.AspNetCore.Mvc;
using Musa.Catalogo.Application;
using Musa.Catalogo.Contracts;
using Musa.Catalogo.Domain;
using Musa.Catalogo.Infrastructure;
using Musa.Notificaciones;
using Musa.Ribosoma;
using Musa.Ventas.Application;
using Musa.Ventas.Domain;
using Musa.Ventas.Infrastructure;

namespace Musa.Api;

public sealed record CuerpoPrecio(decimal Precio);
public sealed record CuerpoCantidad(int Cantidad);
public sealed record CuerpoSubirPrecios(decimal Porcentaje, bool Simular = true);

/// <summary>Los endpoints de las células EUCARIOTAS (con capas): lo que ESCRIBE pasa por sus casos de uso, nunca por el ribosoma.</summary>
internal static class EndpointsCelulas
{
    public static void MapCatalogo(this IEndpointRouteBuilder app)
    {
        // Lecturas genéricas: las categorías no tienen reglas (CRUD completo); las obras SÍ, así que el ribosoma solo las lee.
        app.MapRibosoma<CatalogoDbContext, Categoria>("Catálogo", "categorias");
        app.MapRibosoma<CatalogoDbContext, Obra>("Catálogo", "obras", Capacidades.Lectura);

        app.MapGet("/api/obras/{id:int}", async (int id, ICatalogoApi catalogo, CancellationToken ct) =>
                ResultadosHttp.Ok(await catalogo.ObtenerObraAsync(id, ct)))
           .WithTags("Célula Catálogo")
           .WithSummary("Pide una obra a Catálogo por su MEMBRANA (ICatalogoApi), como lo haría otra célula")
           .WithDescription("Prueba 1 (existe), 21 (existe), 29 (sin base: retirada → 409) y 99999 (no existe → 404).");

        var g = app.MapGroup("/api/catalogo/obras").WithTags("Célula Catálogo");
        g.MapPost("/", async (CatalogarObraCommand cmd, CatalogarObraHandler h, CancellationToken ct) =>
            {
                var r = await h.ManejarAsync(cmd, ct);
                return r.EsExito ? Results.Created($"/api/catalogo/obras/{r.Valor.ProductoId}", r.Valor) : ResultadosHttp.Problema(r.Error!);
            })
         .WithSummary("Cataloga una obra nueva (el ADN valida; la base rechaza códigos duplicados o categorías inexistentes)");
        g.MapPut("/{id:int}/precio", async (int id, CuerpoPrecio b, CambiarPrecioHandler h, CancellationToken ct) => ResultadosHttp.Ok(await h.ManejarAsync(id, b.Precio, ct)))
         .WithSummary("Cambia el precio → hormona PrecioActualizado → la auditoría la anota (ejercicio 74 sin trigger)");
        g.MapPost("/{id:int}/reponer", async (int id, CuerpoCantidad b, ReponerStockHandler h, CancellationToken ct) => ResultadosHttp.Ok(await h.ManejarAsync(id, b.Cantidad, ct)))
         .WithSummary("Repone stock");
        g.MapPost("/{id:int}/retirar", async (int id, RetirarObraHandler h, CancellationToken ct) => ResultadosHttp.Ok(await h.ManejarAsync(id, retirar: true, ct)))
         .WithSummary("Retira la obra de la venta (Activo = 0)");
        g.MapPost("/{id:int}/reactivar", async (int id, RetirarObraHandler h, CancellationToken ct) => ResultadosHttp.Ok(await h.ManejarAsync(id, retirar: false, ct)))
         .WithSummary("Vuelve a poner la obra a la venta");
        g.MapPost("/{id:int}/reservar", async (int id, CuerpoCantidad b, ReservarStockHandler h, CancellationToken ct) => ResultadosHttp.Ok(await h.ManejarAsync(id, b.Cantidad, ct)))
         .WithSummary("Ejercicio 95: reserva SIN sobreventa (UPDATE … WHERE Stock >= @n, atómico)")
         .WithDescription("Prueba con la obra 14 (poco stock): 5 unidades y luego 100. La segunda devuelve 409.");

        var c = app.MapGroup("/api/catalogo").WithTags("Célula Catálogo");
        c.MapPost("/categorias/{id:int}/subir-precios", async (int id, CuerpoSubirPrecios b, SubirPreciosHandler h, CancellationToken ct) =>
                ResultadosHttp.Ok(await h.ManejarAsync(id, b.Porcentaje, b.Simular, ct)))
         .WithSummary("Ejercicios 74 y 75: sube un % y devuelve el antes y el después (UPDATE … OUTPUT). simular = true no escribe");
        c.MapPost("/importar", async (HttpRequest req, [FromQuery] bool? simular, ImportarCatalogoHandler h, CancellationToken ct) =>
            {
                using var lector = new StreamReader(req.Body);
                return ResultadosHttp.Ok(await h.ManejarAsync(await lector.ReadToEndAsync(ct), simular ?? true, ct));
            })
         .Accepts<string>("text/csv")
         .WithSummary("Ejercicio 76: MERGE desde un CSV (staging). ?simular=false para aplicar")
         .WithDescription("Cuerpo text/csv:\nCodigoProducto,NombreProducto,CategoriaID,Precio,Stock\nPINT-002,Acuarela Puerto de Valparaíso,1,359.99,50\nLIB-005,Guayasamín - Obra Esencial,6,19.99,120");
    }

    public static void MapVentas(this IEndpointRouteBuilder app)
    {
        app.MapRibosoma<VentasDbContext, Pedido>("Ventas", "pedidos", Capacidades.Lectura);

        var g = app.MapGroup("/api/pedidos").WithTags("Célula Ventas");

        // ═══ FLUJO "CREAR PEDIDO" · PASO 1 · [Organismo] Musa.Api
        // Entra el POST. .NET convierte el JSON en CrearPedidoCommand e inyecta CrearPedidoHandler.
        // Siguiente: PASO 2 en Musa.Ventas.Application/CrearPedido.cs
        g.MapPost("/", async (CrearPedidoCommand cmd, CrearPedidoHandler handler, CancellationToken ct) =>
            {
                var r = await handler.ManejarAsync(cmd, ct);
                // ═══ PASO 12 · [Organismo] éxito → 201 Created; error → ResultadosHttp traduce TipoError a 400/404/409.
                // El recibo (PASOS 13–14) puede llegar DESPUÉS de esta respuesta: corre en otro hilo.
                return r.EsExito ? Results.Created($"/api/pedidos/{r.Valor.PedidoId}", r.Valor) : ResultadosHttp.Problema(r.Error!);
            })
         .WithSummary("Ejercicios 70 y 72: crea un pedido. Catálogo reserva el stock (atómico) y Ventas guarda; si falla, compensa")
         .WithDescription("""{ "clienteId": 7, "sucursalId": 8, "empleadoId": 8, "lineas": [ { "productoId": 21, "cantidad": 2 }, { "productoId": 23, "cantidad": 3 } ] }""")
         .Produces<PedidoCreadoDto>(StatusCodes.Status201Created)
         .ProducesProblem(StatusCodes.Status400BadRequest)
         .ProducesProblem(StatusCodes.Status409Conflict);

        g.MapGet("/{id:int}", async (int id, ObtenerPedidoHandler h, CancellationToken ct) => ResultadosHttp.Ok(await h.ManejarAsync(id, ct)))
         .WithSummary("Un pedido con sus líneas (el agregado completo)");

        g.MapPost("/{id:int}/{accion}", async (int id, string accion, CambiarEstadoHandler h, CancellationToken ct) =>
                Enum.TryParse<AccionPedido>(accion, ignoreCase: true, out var a) && Enum.IsDefined(a)
                    ? ResultadosHttp.Ok(await h.ManejarAsync(id, a, ct))
                    : Results.Problem(statusCode: 400, title: "Pedido.AccionDesconocida", detail: "La acción debe ser enviar, completar o cancelar."))
         .WithSummary("Máquina de estados: enviar · completar · cancelar (cancelar devuelve el stock)");

        var m = app.MapGroup("/api/ventas/mantenimiento").WithTags("Célula Ventas");
        m.MapPost("/recalcular-totales", async ([FromQuery] bool? simular, IMantenimientoVentas mant, CancellationToken ct) =>
                Results.Ok(await mant.RecalcularTotalesAsync(simular ?? true, ct)))
         .WithSummary("Ejercicio 77: detecta totales descuadrados y los corrige con UN UPDATE (?simular=false)");
        m.MapPost("/purgar-cancelados", async ([FromQuery] bool? simular, IMantenimientoVentas mant, CancellationToken ct) =>
                Results.Ok(await mant.PurgarCanceladosAsync(simular ?? true, ct)))
         .WithSummary("Ejercicio 78: borra los cancelados (hijos primero) en una transacción; simular = ROLLBACK");
    }

    public static void MapNotificaciones(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/notificaciones/auditoria-precios", (BitacoraDePrecios bitacora) => bitacora.Entradas)
           .WithTags("Célula Notificaciones")
           .WithSummary("Ejercicio 74: la auditoría de precios, armada con la hormona PrecioActualizado");
}
