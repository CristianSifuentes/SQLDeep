using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 27 · DC23, la bandeja de salida para las hormonas del bus. Primero la CARACTERIZACIÓN: qué publica hoy el caso
/// de uso, en qué orden, y la superficie que enseña la escena 4. Se escribieron antes del cambio.
/// </summary>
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
}
