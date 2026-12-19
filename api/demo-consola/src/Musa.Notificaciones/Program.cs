using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Musa.Notificaciones;
using Musa.Plataforma;

// Escena 32 · Notificaciones en su PROPIO proceso. Escena 36 · y con su PROPIO código: depende solo de Musa.Contratos (las
// hormonas) y de Musa.Plataforma (el transporte). Escucha la cola «musa.Notificaciones.PedidoCreado» del broker de MUSA_BUS.
Console.OutputEncoding = Encoding.UTF8;
var amqp = Environment.GetEnvironmentVariable("MUSA_BUS")
           ?? throw new InvalidOperationException("Falta MUSA_BUS (amqp://usuario:clave@host:5672): este proceso solo vive junto a un broker.");

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders(); // la salida es la de las células, como en el demo
builder.Services.AddSingleton<IDirectorioDeClientes, DirectorioEnMemoria>();
builder.Services.AddSingleton<ICanal, EmailEnConsola>();
builder.Services.AddSingleton<ICanal, WhatsAppEnConsola>();
builder.Services.AddSingleton<AvisosDePedido>();

// Escena 35 · MUSA_BANDEJA (cadena de conexión de SQL Server) = bandeja compartida entre instancias; sin ella, en memoria.
var bandejaSql = Environment.GetEnvironmentVariable("MUSA_BANDEJA");
if (string.IsNullOrWhiteSpace(bandejaSql))
    builder.Services.AddSingleton<IBandejaDeEntrada, BandejaDeEntrada>();
else
    builder.Services.AddSingleton<IBandejaDeEntrada>(await BandejaDeEntradaSql.CrearAsync(bandejaSql));
builder.Services.AddSingleton(new Uri(amqp));
builder.Services.AddHostedService<ReceptorRemoto>();

await builder.Build().RunAsync();
