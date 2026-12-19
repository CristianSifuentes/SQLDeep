using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 42 · observabilidad: seguir un pedido de punta a punta. Primero la CARACTERIZACIÓN de lo que no puede cambiar:
/// sin nadie que escuche trazas, el bus funciona igual; y el v1 que ya está grabado se sigue leyendo.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class ObservabilidadTests
{
    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Sin_quien_escuche_trazas_el_bus_entrega_igual()
    {
        Assert.Null(Activity.Current);
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var recibidos = new List<int>();
        bus.Suscribir<PedidoCreado>("A", (e, _) => { lock (recibidos) recibidos.Add(e.PedidoId); return Task.CompletedTask; });

        for (var i = 1; i <= 5; i++) await bus.PublicarAsync(new PedidoCreado(i, 6, i));
        await bus.EsperarInactivoAsync();

        Assert.Equal([1, 2, 3, 4, 5], recibidos);
    }

    [Theory]
    [InlineData("PedidoCreado")]
    [InlineData("PedidoEnviado")]
    [InlineData("SubPedidoEnviado")]
    public void El_v1_grabado_se_sigue_leyendo(string tipo)
    {
        var t = typeof(PedidoCreado).Assembly.GetType($"Musa.Contratos.{tipo}")!;
        var h = (IHormona)ContratoHormonas.Leer(t, Encoding.UTF8.GetBytes(Grabaciones.Leer($"hormona-{tipo}.v1.json")));

        Assert.StartsWith("0b9c3f1e", h.EventoId.ToString());
    }

    // ── Funciones de aptitud: un pedido se sigue de punta a punta ─────────────────────────

    /// <summary>Recoge los tramos de «Musa» que terminan. Cada prueba filtra por SU traza: otras corren en paralelo.</summary>
    private sealed class Tramos : IDisposable
    {
        private readonly ActivityListener _oyente;
        public ConcurrentQueue<Activity> Terminados { get; } = new();
        public Tramos()
        {
            _oyente = new ActivityListener
            {
                ShouldListenTo = f => f.Name == Trazas.Nombre,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = a => Terminados.Enqueue(a),
            };
            ActivitySource.AddActivityListener(_oyente);
        }
        public List<Activity> De(ActivityTraceId traza) => [.. Terminados.Where(a => a.TraceId == traza)];
        public void Dispose() => _oyente.Dispose();
    }

    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);

    private static ServicioPedidos Servicio(IRepositorioPedidos repo, IBusDeEventos bus) =>
        new(Catalogo, new VariantesEnMemoria(Catalogo), repo,
            new CalculadoraDescuentos([new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()]),
            bus, new GeografiaEnMemoria(), TimeProvider.System);

    private static async Task<ActivityTraceId> CrearUnPedido(Tramos tramos, IRepositorioPedidos repo, IBusDeEventos bus)
    {
        using var raiz = Trazas.Fuente.StartActivity("prueba")!; // la traza de esta prueba
        await Servicio(repo, bus).CrearAsync(new SolicitudPedido(6, 5, 5, [(22, 1)]));
        return raiz.TraceId;
    }

    [Fact] // Una sola traza: crear → publicar → cada receptor, y cada receptor es hijo del tramo que publicó
    public async Task Crear_un_pedido_deja_una_sola_traza_hasta_cada_receptor()
    {
        using var tramos = new Tramos();
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) => Task.CompletedTask);
        bus.Suscribir<PedidoCreado>("Analítica", (_, _) => Task.CompletedTask);

        var traza = await CrearUnPedido(tramos, new PedidosEnMemoria(), bus);
        await bus.EsperarInactivoAsync();
        var t = tramos.De(traza);

        var crear = Assert.Single(t, a => a.DisplayName == "crear pedido");
        var publicar = Assert.Single(t, a => a.DisplayName == "publicar PedidoCreado");
        Assert.Equal(201, crear.GetTagItem("musa.pedido_id"));
        Assert.Equal(201, publicar.GetTagItem("musa.pedido_id"));
        Assert.Equal(ActivityKind.Producer, publicar.Kind);
        var receptores = t.Where(a => a.Kind == ActivityKind.Consumer).ToList();
        Assert.Equal(["Analítica procesa PedidoCreado", "Notificaciones procesa PedidoCreado"], receptores.Select(a => a.DisplayName).Order());
        Assert.All(receptores, r => Assert.Equal(publicar.SpanId, r.ParentSpanId));
        Assert.All(receptores, r => Assert.Equal("ok", r.GetTagItem("musa.resultado")));
    }

    [Fact] // El caso difícil: el broker estaba caído y el relevo publica DESPUÉS, fuera de cualquier traza. Sigue siendo la del pedido.
    public async Task Lo_que_publica_el_relevo_despues_sigue_en_la_traza_del_pedido()
    {
        using var tramos = new Tramos();
        var broker = new BrokerSimulado(new BusEnMemoria()) { FallarProximas = 1 };
        broker.Suscribir<PedidoCreado>("Notificaciones", (_, _) => Task.CompletedTask);
        var repo = new PedidosEnMemoria();

        var traza = await CrearUnPedido(tramos, repo, broker);
        Assert.Single(repo.BandejaDeSalida.Pendientes);
        await Task.Run(() => repo.BandejaDeSalida.DespacharAsync(broker)); // otra tarea, sin traza ambiente
        await broker.EsperarInactivoAsync();
        var t = tramos.De(traza);

        var despachar = Assert.Single(t, a => a.DisplayName == "despachar PedidoCreado" && t.Any(p => p.ParentSpanId == a.SpanId));
        var recibe = Assert.Single(t, a => a.DisplayName == "Notificaciones procesa PedidoCreado");
        Assert.Equal(traza, recibe.TraceId);
        Assert.Contains(t, a => a.DisplayName == "publicar PedidoCreado" && a.ParentSpanId == despachar.SpanId && recibe.ParentSpanId == a.SpanId);
    }

    [Fact] // Los reintentos quedan como eventos del tramo; un muerto guarda su traceparent para encontrarle el origen
    public async Task Reintentos_y_muertos_quedan_en_la_traza()
    {
        using var tramos = new Tramos();
        var bus = new BusEnMemoria(new BandejaDeEntrada(), new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(1)));
        var lento = 0;
        bus.Suscribir<PedidoCreado>("Facturación", (_, _) => ++lento < 3 ? throw new TimeoutException("lento") : Task.CompletedTask);
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) => throw new FallaPermanente("el cliente 999 no existe"));

        ActivityTraceId traza;
        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            using (var raiz = Trazas.Fuente.StartActivity("prueba")!)
            {
                traza = raiz.TraceId;
                await bus.PublicarAsync(new PedidoCreado(901, 999, 10m));
            }
            await bus.EsperarInactivoAsync();
        }
        finally { Console.SetOut(original); }
        var t = tramos.De(traza);

        var facturacion = Assert.Single(t, a => a.DisplayName == "Facturación procesa PedidoCreado");
        Assert.Equal(2, facturacion.Events.Count(e => e.Name == "intento fallido"));
        Assert.Equal("ok al intento 3", facturacion.GetTagItem("musa.resultado"));
        var notificaciones = Assert.Single(t, a => a.DisplayName == "Notificaciones procesa PedidoCreado");
        Assert.Equal(ActivityStatusCode.Error, notificaciones.Status);
        Assert.Equal(traza, Trazas.Importar(Assert.Single(bus.MensajesMuertos).Traza).TraceId);
    }

    [Fact] // La hora del hecho nace sola, como el EventoId
    public void Una_hormona_nueva_dice_cuando_ocurrio()
    {
        var antes = DateTimeOffset.UtcNow;
        var e = new PedidoCreado(1, 6, 10m);

        Assert.InRange(e.OcurrioEn!.Value, antes, DateTimeOffset.UtcNow);
    }
}
