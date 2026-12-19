using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Musa.Demo;
using Musa.Demo.Aplicacion;
using Musa.Demo.Curacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Escenas;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Musa.Plataforma.ServiceBus;
using Musa.Plataforma.Sqs;
using Musa.Demo.Puertos;

Console.OutputEncoding = Encoding.UTF8;

// ── Raíz de composición: el ÚNICO lugar que conoce las clases concretas ─────────────
var servicios = new ServiceCollection();

var conexion = Environment.GetEnvironmentVariable("MUSA_CONN");
if (string.IsNullOrWhiteSpace(conexion))
    servicios.AddSingleton<ILectorCatalogo>(_ => new CatalogoEnMemoria());
else
    servicios.AddSingleton<ILectorCatalogo>(_ => new CatalogoSqlServer(conexion));

servicios.AddSingleton<IRepositorioPedidos, PedidosEnMemoria>();
servicios.AddSingleton<BandejaDeEntrada>();                     // escena 20: cada receptor procesa cada hormona una vez (R18)
// Escena 28 · R19: 3 intentos con espera creciente; lo que no sale queda en mensajes muertos, por receptor.
// Escena 30 · con MUSA_BUS=amqp://… el MISMO demo corre sobre RabbitMQ: cambiar de transporte es esta línea.
// Escena 40 · con MUSA_SERVICEBUS, sobre Azure Service Bus (emulador o real). La cadena sale de dotnet user-secrets o de una
// variable de entorno (que gana): nunca del código ni del repositorio.
var configuracion = new ConfigurationBuilder().AddUserSecrets(typeof(Program).Assembly, optional: true).AddEnvironmentVariables().Build();
var serviceBus = configuracion["MUSA_SERVICEBUS"];
var amqp = Environment.GetEnvironmentVariable("MUSA_BUS");
// Escena 41 · con MUSA_SQS (una URL de ElasticMQ o LocalStack, o «aws») el mismo demo corre sobre Amazon SQS; MUSA_SNS da el abanico.
var sqs = Environment.GetEnvironmentVariable("MUSA_SQS");
var politicaBus = new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(50), PoliticaDeReintentos.FallaDeclaradaPermanente); // escena 34
if (!string.IsNullOrWhiteSpace(serviceBus))
    servicios.AddSingleton<IBusDeEventos>(sp => BusServiceBus.ConectarAsync(serviceBus, configuracion["MUSA_SERVICEBUS_ADMIN"] ?? serviceBus,
                                                                            sp.GetRequiredService<BandejaDeEntrada>(), politicaBus).GetAwaiter().GetResult());
else if (!string.IsNullOrWhiteSpace(sqs))
    servicios.AddSingleton<IBusDeEventos>(sp =>
    {
        var (clienteSqs, clienteSns) = ClientesSqs.Desde(sqs, Environment.GetEnvironmentVariable("MUSA_SNS"));
        return BusSqs.ConectarAsync(clienteSqs, clienteSns, sp.GetRequiredService<BandejaDeEntrada>(), politicaBus).GetAwaiter().GetResult();
    });
else if (string.IsNullOrWhiteSpace(amqp))
    servicios.AddSingleton<IBusDeEventos>(sp => new BusEnMemoria(sp.GetRequiredService<BandejaDeEntrada>(), politicaBus));
else
    servicios.AddSingleton<IBusDeEventos>(sp => BusRabbitMq.ConectarAsync(new Uri(amqp), sp.GetRequiredService<BandejaDeEntrada>(),
                                                                          politicaBus).GetAwaiter().GetResult()); // al arrancar
servicios.AddSingleton(TimeProvider.System);

servicios.AddSingleton<IReglaDescuento, DescuentoRegular>();
servicios.AddSingleton<IReglaDescuento, DescuentoPremium>();
servicios.AddSingleton<IReglaDescuento, DescuentoCorporativo>();
servicios.AddSingleton<IReglaDescuento, DescuentoVip>();      // abierto/cerrado: VIP = una línea más
servicios.AddTransient<CalculadoraDescuentos>();
servicios.AddScoped<ServicioPedidos>();

// R1 cerrado: los notificadores reciben su pasarela; la consola es solo un adaptador.
servicios.AddSingleton<IPasarelaEmail, EmailEnConsola>();
servicios.AddSingleton<IPasarelaWhatsApp, WhatsAppEnConsola>();
servicios.AddSingleton<Notificador, NotificadorEmail>();
servicios.AddSingleton<Notificador, NotificadorWhatsApp>();
servicios.AddSingleton<Inventario>();
servicios.AddSingleton<Notificaciones>();
servicios.AddSingleton<ProgramaLealtad>();

// Escena 12 · ventas por subdivisión. El ORDEN importa: primero la pieza específica, al final la red de seguridad.
servicios.AddSingleton<ILectorGeografia, GeografiaEnMemoria>();
servicios.AddSingleton<IAgrupadorGeografico, AgruparPorSubdivision>();
servicios.AddSingleton<IAgrupadorGeografico, AgruparPorPais>();
servicios.AddSingleton<AnaliticaVentas>();

// Escena 13 · organigrama (Empleados.JefeID propuesto, en memoria).
servicios.AddSingleton<ILectorOrganigrama, OrganigramaEnMemoria>();

// Escena 14 · variantes (futura tabla Variantes, en memoria). Una línea: lo demás las recibe por constructor.
servicios.AddSingleton<ILectorVariantes, VariantesEnMemoria>();

// Escena 22 · curación: proyecciones que solo leen. Se suscriben al bus como cualquier receptor.
servicios.AddSingleton<Tendencias>();

// Escena 19 · creadores. El rol vive en la autoría, no en la persona.
servicios.AddSingleton<ILectorCreadores, CreadoresEnMemoria>();

// Escena 18 · ejemplares. La reserva es atómica: entre muchos compradores a la vez, gana uno.
servicios.AddSingleton<IRegistroReservas, ReservasEnMemoria>();
servicios.AddScoped<ServicioEjemplares>();

// Escena 29 · un precio acordado se usa una vez entre TODOS los pedidos (atómico, como la reserva de la 18).
servicios.AddSingleton<IRegistroAcuerdos, AcuerdosEnMemoria>();
servicios.AddScoped<ServicioAcuerdos>();
servicios.AddScoped<ServicioPiezaNegociada>();               // escena 31: aceptar una pieza única la aparta

// Escena 17 · vendedores. Musa es el #1; todo lo que existe le pertenece.
servicios.AddSingleton<ILectorVendedores, VendedoresEnMemoria>();

// Escena 15 · entes externos. DC17: la fuente oficial de países son los datos importados (cero llamadas externas).
// DC16: el proveedor real, si se usa, pasa por IHttpClientFactory con resiliencia estándar en el borde.
servicios.AddSingleton<IFuentePaises, PaisesImportados>();
servicios.AddHttpClient<PaisesRestCountries>(c => c.BaseAddress = new Uri("https://restcountries.com/"))
         .AddStandardResilienceHandler();

servicios.AddSingleton<ICargoEnvio, EnvioBase>();
servicios.AddSingleton<ICargoEnvio, EmbalajeFragil>();
servicios.AddSingleton<ICargoEnvio, SeguroDeObra>();
servicios.AddSingleton<ICargoEnvio, CertificadoAutenticidad>();
servicios.AddSingleton<ICargoEnvio, EnvioInternacional>();
servicios.AddSingleton<CotizadorEnvio>();

servicios.AddSingleton<OperacionSingleton>();
servicios.AddScoped<OperacionScoped>();
servicios.AddTransient<OperacionTransient>();

foreach (var escena in typeof(IEscena).Assembly.GetTypes()
             .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IEscena).IsAssignableFrom(t)))
    servicios.AddTransient(typeof(IEscena), escena);

await using var proveedor = servicios.BuildServiceProvider(
    new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

// Conectar receptores a las hormonas. Ventas no se entera de quién escucha.
var bus = proveedor.GetRequiredService<IBusDeEventos>();
// Escena 32 · un receptor puede vivir en OTRO proceso (Musa.Notificaciones). Entonces este no se suscribe: la cola es la misma.
var remotos = (Environment.GetEnvironmentVariable("MUSA_RECEPTORES_REMOTOS") ?? "")
              .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
if (!remotos.Contains("Notificaciones"))
    bus.Suscribir<PedidoCreado>("Notificaciones", proveedor.GetRequiredService<Notificaciones>().AlCrearseUnPedido);
bus.Suscribir<PedidoEnviado>("Inventario", proveedor.GetRequiredService<Inventario>().AlEnviarseUnPedido);
bus.Suscribir<PedidoCreado>("Analítica", proveedor.GetRequiredService<AnaliticaVentas>().AlCrearseUnPedido);
bus.Suscribir<PedidoEnviado>("Curación", proveedor.GetRequiredService<Tendencias>().AlEnviarseUnPedido);

// ── Ejecución ──────────────────────────────────────────────────────────────────────
using var cancelar = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancelar.Cancel(); };

// Escena 32 · con un broker, el relevo de la bandeja de salida da vueltas en segundo plano (en memoria no hace falta).
if (!string.IsNullOrWhiteSpace(amqp) || !string.IsNullOrWhiteSpace(serviceBus) || !string.IsNullOrWhiteSpace(sqs))
    _ = new RelevoBandejaDeSalida(proveedor.GetRequiredService<IRepositorioPedidos>().BandejaDeSalida, bus, TimeSpan.FromSeconds(5))
        .CorrerAsync(cancelar.Token);

var catalogo = proveedor.GetRequiredService<ILectorCatalogo>();
Ui.Encabezado("Musa · tienda online de arte · demo de código mantenible y evolutivo");
Ui.Info($"Catálogo: {catalogo.Origen}");
Ui.Info($"Bus:      {(!string.IsNullOrWhiteSpace(serviceBus) ? "Azure Service Bus (MUSA_SERVICEBUS)" : !string.IsNullOrWhiteSpace(sqs) ? $"Amazon SQS (MUSA_SQS{(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MUSA_SNS")) && sqs != "aws" ? ", sin SNS" : " + SNS")})" : string.IsNullOrWhiteSpace(amqp) ? "en memoria (Channel)" : "RabbitMQ (MUSA_BUS)")}{(remotos.Length == 0 ? "" : $" · receptores en otro proceso: {string.Join(", ", remotos)}")}");

int[] numeros;
using (var scope = proveedor.CreateScope())
    numeros = [.. scope.ServiceProvider.GetServices<IEscena>().Select(e => e.Numero).Order()];

if (args.Contains("--todas"))
{
    foreach (var n in numeros) await Correr(n);
    return;
}
if (args.Length == 2 && args[0] == "--escena" && int.TryParse(args[1], out var unica))
{
    await Correr(unica);
    return;
}

while (!cancelar.IsCancellationRequested)
{
    using (var scope = proveedor.CreateScope())
    {
        Console.WriteLine();
        foreach (var e in scope.ServiceProvider.GetServices<IEscena>().OrderBy(e => e.Numero))
            Console.WriteLine($"  {e.Numero,2}. {e.Titulo}");
        Console.WriteLine("   T. Todas en orden      Q. Salir");
    }
    Console.Write("\n¿Qué escena? ");
    var opcion = Console.ReadLine()?.Trim().ToUpperInvariant();
    if (opcion is null or "Q") break;
    if (opcion == "T") { foreach (var n in numeros) await Correr(n); continue; }
    if (int.TryParse(opcion, out var numero)) await Correr(numero);
}

async Task Correr(int numero)
{
    using var scope = proveedor.CreateScope(); // un scope por escena = una "petición"
    var escena = scope.ServiceProvider.GetServices<IEscena>().FirstOrDefault(e => e.Numero == numero);
    if (escena is null) { Ui.Mal($"No existe la escena {numero}."); return; }

    Ui.Encabezado($"{escena.Numero}. {escena.Titulo}");
    Ui.Concepto(escena.Idea, escena.Analogia);
    try
    {
        await escena.EjecutarAsync(cancelar.Token);
    }
    catch (OperationCanceledException) when (cancelar.IsCancellationRequested)
    {
        Ui.Mal("Cancelado por el usuario.");
        return;
    }
    Ui.Entrevista(escena.Entrevista.Pregunta, escena.Entrevista.Respuesta);
}
