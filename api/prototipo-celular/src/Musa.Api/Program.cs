using System.Text.Json.Serialization;
using Musa.Api;
using Musa.Catalogo.Infrastructure;
using Musa.Clientes;
using Musa.Consultas.Infrastructure;
using Musa.Messaging;
using Musa.Notificaciones;
using Musa.Organizacion;
using Musa.Ventas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ═══ ORGANISMO: une el torrente sanguíneo y las células. Cada célula se registra con UNA línea. ═══
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<SistemaInmuneHttp>();     // ninguna excepción sale como 500 sin explicación
builder.Services.AddOpenApi();                                 // genera /openapi/v1.json a partir de los endpoints
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddBusEnMemoria();                            // el torrente sanguíneo (y el microscopio)

var config = builder.Configuration;                            // ConnectionStrings:Musa o MUSA_CONN
builder.Services.AddOrganizacion(config);                      // procariota: Paises, Sucursales, Empleados
builder.Services.AddClientes(config);                          // procariota: TiposCliente, Clientes
builder.Services.AddCatalogoModule(config);                    // eucariota: Categorias, Productos (Obra)
builder.Services.AddVentasModule(config);                      // eucariota: Pedidos, DetallePedidos
builder.Services.AddNotificaciones();                          // procariota: solo reacciona a hormonas
builder.Services.AddConsultasModule(config);                   // la vista de lectura sobre las 9 tablas (LINQ)

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();     // «/» → wwwroot/index.html: el ESCRITORIO (Kay, Xerox PARC)
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                    // el documento: /openapi/v1.json
    app.UseSwaggerUI(options =>          // la interfaz: /swagger
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Musa · organismo celular");
        options.DocumentTitle = "Musa · organismo celular";
    });
}

// Cada célula se ve como un grupo (tag) en Swagger y como una ventana en el escritorio.
app.MapOrganizacion();
app.MapClientes();
app.MapCatalogo();
app.MapVentas();
app.MapNotificaciones();
app.MapConsultas();
app.MapOrganismo();

app.Run();

/// <summary>Visible para WebApplicationFactory&lt;Program&gt; en las pruebas de integración.</summary>
public partial class Program;
