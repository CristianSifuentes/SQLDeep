using Musa.Api;
using Musa.Catalogo.Contracts;
using Musa.Catalogo.Infrastructure;
using Musa.Consultas.Infrastructure;
using Musa.Messaging;
using Musa.Notificaciones;
using Musa.Ventas.Application;
using Musa.Ventas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ORGANISMO: une el torrente sanguíneo y las células. Cada célula se registra con UNA línea.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();          // genera /openapi/v1.json a partir de los endpoints
builder.Services.AddBusEnMemoria();
builder.Services.AddCatalogoModule();
builder.Services.AddVentasModule();
builder.Services.AddNotificaciones();
builder.Services.AddConsultasModule(builder.Configuration);   // lecturas con LINQ + EF Core (ConnectionStrings:Musa o MUSA_CONN)

var app = builder.Build();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                    // el documento: /openapi/v1.json
    app.UseSwaggerUI(options =>          // la interfaz: /swagger
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Musa · prototipo celular");
        options.DocumentTitle = "Musa · prototipo celular";
    });
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

// Cada célula se ve como un grupo (tag) en Swagger.
app.MapGet("/api/obras/{id:int}", async (int id, ICatalogoApi catalogo, CancellationToken ct) =>
    {
        var r = await catalogo.ObtenerObraAsync(id, ct);
        return r.EsExito ? Results.Ok(r.Valor) : ResultadosHttp.Problema(r.Error!);
    })
    .WithTags("Célula Catálogo")
    .WithSummary("Pide una obra a Catálogo por su membrana (ICatalogoApi)")
    .WithDescription("Prueba 1 (existe), 21 (existe), 29 (retirada → 409) y 99 (no existe → 404).")
    .Produces<ObraEnVenta>()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict);

// ═══ FLUJO "CREAR PEDIDO" · PASO 1 de 14 · [Organismo] Musa.Api
// Entra el POST. .NET convierte el JSON en CrearPedidoCommand e inyecta CrearPedidoHandler
// (registrado por AddVentasModule). Siguiente: PASO 2 en Musa.Ventas.Application/CrearPedido.cs
app.MapPost("/api/pedidos", async (CrearPedidoCommand cmd, CrearPedidoHandler handler, CancellationToken ct) =>
    {
        var r = await handler.ManejarAsync(cmd, ct);
        // ═══ PASO 12 de 14 · [Organismo] Musa.Api
        // El handler devolvió Result<PedidoCreadoDto>. Éxito → 201 Created.
        // Error → ResultadosHttp traduce TipoError a 400/404/409 (ProblemDetails).
        // El recibo (PASOS 13–14) puede llegar DESPUÉS de esta respuesta: corre en otro hilo.
        return r.EsExito
            ? Results.Created($"/api/pedidos/{r.Valor.PedidoId}", r.Valor)
            : ResultadosHttp.Problema(r.Error!);
    })
    .WithTags("Célula Ventas")
    .WithSummary("Crea un pedido: Ventas pide precios a Catálogo y libera la hormona PedidoCreado")
    .WithDescription("Si se crea, Notificaciones escribe \"Recibo enviado…\" en la consola del servidor.")
    .Produces<PedidoCreadoDto>(StatusCodes.Status201Created)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict);

// Célula Consultas: los ejercicios de SQL en LINQ y lecturas para la API (ver EndpointsConsultas.cs).
app.MapConsultas();

app.Run();
