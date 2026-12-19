using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Musa.Notificaciones;

// Escena 32 · la célula Notificaciones en su PROPIO proceso. Es la misma clase que corre dentro del demo:
// cambió dónde vive, no lo que hace. Escucha la cola «musa.Notificaciones.PedidoCreado» del broker de MUSA_BUS.
Console.OutputEncoding = Encoding.UTF8;
var amqp = Environment.GetEnvironmentVariable("MUSA_BUS")
           ?? throw new InvalidOperationException("Falta MUSA_BUS (amqp://usuario:clave@host:5672): este proceso solo vive junto a un broker.");

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders(); // la salida es la de las células, como en el demo
builder.Services.AddSingleton<ILectorCatalogo>(_ => new CatalogoEnMemoria());
builder.Services.AddSingleton<IPasarelaEmail, EmailEnConsola>();
builder.Services.AddSingleton<IPasarelaWhatsApp, WhatsAppEnConsola>();
builder.Services.AddSingleton<Notificador, NotificadorEmail>();
builder.Services.AddSingleton<Notificador, NotificadorWhatsApp>();
builder.Services.AddSingleton<Notificaciones>();
// Escena 35 · MUSA_BANDEJA (cadena de conexión de SQL Server) = bandeja compartida entre instancias; sin ella, en memoria.
var bandejaSql = Environment.GetEnvironmentVariable("MUSA_BANDEJA");
if (string.IsNullOrWhiteSpace(bandejaSql))
    builder.Services.AddSingleton<IBandejaDeEntrada, BandejaDeEntrada>();
else
    builder.Services.AddSingleton<IBandejaDeEntrada>(await BandejaDeEntradaSql.CrearAsync(bandejaSql));
builder.Services.AddSingleton(new Uri(amqp));
builder.Services.AddHostedService<ReceptorRemoto>();

await builder.Build().RunAsync();
