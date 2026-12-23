using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Musa.Demo.Puertos;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 27 · DC23, la bandeja de salida para las hormonas del bus. Primero la CARACTERIZACIÓN: qué publica hoy el caso
/// de uso, en qué orden, y la superficie que enseña la escena 4. Se escribieron antes del cambio.
/// </summary>
[Collection(nameof(ConsolaCompartida))] // el bus escribe en consola cuando un receptor ignora un duplicado
public class BandejaDeSalidaTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);

    private static ServicioPedidos Servicio(IRepositorioPedidos repo, IBusDeEventos bus) =>
        new(Catalogo, new VariantesEnMemoria(Catalogo), repo,
            new CalculadoraDescuentos([new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()]),
            bus, new GeografiaEnMemoria(), TimeProvider.System);

    private static List<IHormona> Escuchar(IBusDeEventos bus)
    {
        var recibidas = new List<IHormona>();
        bus.Suscribir<PedidoCreado>("prueba", (e, _) => { lock (recibidas) recibidas.Add(e); return Task.CompletedTask; });
        bus.Suscribir<PedidoEnviado>("prueba", (e, _) => { lock (recibidas) recibidas.Add(e); return Task.CompletedTask; });
        return recibidas;
    }

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Crear_y_enviar_publican_una_hormona_cada_uno_en_orden()
    {
        var bus = new BusEnMemoria();
        var recibidas = Escuchar(bus);
        var servicio = Servicio(new PedidosEnMemoria(), bus);

        var pedido = (await servicio.CrearAsync(new SolicitudPedido(6, 5, 5, [(2, 2)]))).Valor!;
        await servicio.EnviarAsync(pedido.PedidoId);
        await bus.EsperarInactivoAsync();

        Assert.Collection(recibidas,
            h => Assert.Equal((pedido.PedidoId, pedido.Total), (((PedidoCreado)h).PedidoId, ((PedidoCreado)h).Total)),
            h => Assert.Equal(pedido.PedidoId, ((PedidoEnviado)h).PedidoId));
    }

    [Fact]
    public async Task Cincuenta_pedidos_a_la_vez_publican_cincuenta_PedidoCreado_distintos()
    {
        var bus = new BusEnMemoria();
        var recibidas = Escuchar(bus);
        var servicio = Servicio(new PedidosEnMemoria(), bus);

        await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => servicio.CrearAsync(new SolicitudPedido(6, 5, 5, [(22, 1)]))));
        await bus.EsperarInactivoAsync();

        Assert.Equal(50, recibidas.OfType<PedidoCreado>().Select(e => e.PedidoId).Distinct().Count());
    }

    [Fact] // Lo que enseña la escena 4 (I y D): no debe moverse
    public void La_superficie_que_muestra_la_escena_4_no_cambia()
    {
        Assert.Equal(["SiguienteId", "GuardarAsync", "Obtener", "Todos"],
            typeof(IRepositorioPedidos).GetMethods().Where(m => !m.IsSpecialName).Select(m => m.Name));
        Assert.Equal(["ILectorCatalogo", "ILectorVariantes", "IRepositorioPedidos", "CalculadoraDescuentos", "IBusDeEventos", "ILectorGeografia", "TimeProvider"],
            typeof(ServicioPedidos).GetConstructors().Single().GetParameters().Select(p => p.ParameterType.Name));
    }

    // ── Funciones de aptitud: ninguna hormona se pierde, ninguna produce dos efectos ─────

    [Fact] // El problema que cierra: el broker no está al guardar
    public async Task Con_el_broker_caido_el_pedido_se_crea_y_la_hormona_espera()
    {
        var broker = new BrokerSimulado(new BusEnMemoria()) { FallarProximas = 1 };
        var recibidas = Escuchar(broker);
        var repo = new PedidosEnMemoria();

        var r = await Servicio(repo, broker).CrearAsync(new SolicitudPedido(6, 5, 5, [(22, 1)]));

        Assert.True(r.Exito);
        Assert.NotNull(repo.Obtener(r.Valor!.PedidoId));
        var pendiente = Assert.IsType<PedidoCreado>(Assert.Single(repo.BandejaDeSalida.Pendientes));

        Assert.Equal(1, await repo.BandejaDeSalida.DespacharAsync(broker)); // la próxima vuelta
        await broker.EsperarInactivoAsync();
        Assert.Equal(pendiente.EventoId, Assert.Single(recibidas).EventoId);
        Assert.Empty(repo.BandejaDeSalida.Pendientes);
    }

    [Fact] // El orden de salida es el de llegada: nunca Enviado antes que Creado
    public async Task Lo_que_espera_sale_en_orden()
    {
        var broker = new BrokerSimulado(new BusEnMemoria()) { FallarProximas = 2 };
        var recibidas = Escuchar(broker);
        var repo = new PedidosEnMemoria();
        var servicio = Servicio(repo, broker);

        var pedido = (await servicio.CrearAsync(new SolicitudPedido(6, 5, 5, [(22, 1)]))).Valor!; // falla 1
        await servicio.EnviarAsync(pedido.PedidoId);                                              // falla 2: Creado sigue primero
        Assert.Equal(["PedidoCreado", "SubPedidoEnviado", "PedidoEnviado"],
                     repo.BandejaDeSalida.Pendientes.Select(h => h.GetType().Name)); // desde la escena 25, enviar deja dos

        await repo.BandejaDeSalida.DespacharAsync(broker);
        await broker.EsperarInactivoAsync();
        Assert.Collection(recibidas, h => Assert.IsType<PedidoCreado>(h), h => Assert.IsType<PedidoEnviado>(h));
    }

    [Fact] // Al menos una vez + bandeja de entrada = un solo efecto
    public async Task Si_la_confirmacion_se_pierde_se_republica_y_el_receptor_lo_ignora()
    {
        var broker = new BrokerSimulado(new BusEnMemoria(new BandejaDeEntrada())) { PublicarSinConfirmar = true };
        var efectos = 0;
        broker.Suscribir<PedidoCreado>("Notificaciones", (_, _) => { Interlocked.Increment(ref efectos); return Task.CompletedTask; });
        var repo = new PedidosEnMemoria();

        await Servicio(repo, broker).CrearAsync(new SolicitudPedido(6, 5, 5, [(22, 1)]));
        Assert.Single(repo.BandejaDeSalida.Pendientes); // se publicó, pero sin confirmación sigue en la bandeja
        await repo.BandejaDeSalida.DespacharAsync(broker);
        await broker.EsperarInactivoAsync();

        Assert.Equal(1, efectos);
        Assert.Empty(repo.BandejaDeSalida.Pendientes);
    }

    [Fact] // R19 del lado de salida: nada se reintenta para siempre ni se pierde en silencio
    public async Task Tras_tres_fallas_va_a_mensajes_muertos_y_deja_pasar_a_las_demas()
    {
        var broker = new BrokerSimulado(new BusEnMemoria());
        var recibidas = Escuchar(broker);
        var bandeja = new BandejaDeSalida();
        bandeja.Encolar([new PedidoCreado(901, 6, 10m), new PedidoCreado(902, 6, 20m)]);

        broker.FallarProximas = BandejaDeSalida.MaxIntentos;
        for (var i = 0; i < BandejaDeSalida.MaxIntentos; i++) await bandeja.DespacharAsync(broker);
        await broker.EsperarInactivoAsync();

        var (muerta, motivo) = Assert.Single(bandeja.MensajesMuertos);
        Assert.Equal(901, ((PedidoCreado)muerta).PedidoId);
        Assert.Contains("3 intentos", motivo);
        Assert.Equal(902, ((PedidoCreado)Assert.Single(recibidas)).PedidoId);
        Assert.Empty(bandeja.Pendientes);
    }

    [Fact] // Muchos relevos a la vez no publican dos veces lo mismo
    public async Task Varios_relevos_simultaneos_publican_cada_hormona_una_vez()
    {
        var bus = new BusEnMemoria();
        var recibidas = Escuchar(bus);
        var bandeja = new BandejaDeSalida();
        bandeja.Encolar([.. Enumerable.Range(1, 100).Select(i => new PedidoCreado(i, 6, i))]);

        var salieron = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => bandeja.DespacharAsync(bus))));
        await bus.EsperarInactivoAsync();

        Assert.Equal(100, salieron.Sum());
        Assert.Equal(Enumerable.Range(1, 100), recibidas.Cast<PedidoCreado>().Select(e => e.PedidoId));
    }
}
