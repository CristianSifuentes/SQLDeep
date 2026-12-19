using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Liquidaciones;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 25 · R17, estado por sub-pedido. Primero la CARACTERIZACIÓN: cómo se envía hoy un pedido entero.
/// Estas pruebas se escribieron antes del cambio y no deben ponerse rojas después de él.
/// </summary>
public class EstadoSubPedidoTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    private static readonly Vendedor Galeria = new(2, "Galería", 2, 0.20m);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva", Variante.SinAtributos, 189.99m, 3, VendedorId: 2);
    private static readonly Variante Bloc = new(22, 22, "MAT-003", "Bloc de Acuarela 300 g", Variante.SinAtributos, 22.99m, 180);

    private static Pedido Mixto(int id = 930)
    {
        var p = Pedido.EnLinea(id, 8, Fecha);
        p.AgregarLinea(Bloc, 2);
        p.AgregarLinea(Enmarcada, 1);
        return p;
    }

    private static (ServicioPedidos Servicio, PedidosEnMemoria Repo, BusEnMemoria Bus) Armar()
    {
        var repo = new PedidosEnMemoria();
        var bus = new BusEnMemoria();
        var servicio = new ServicioPedidos(Catalogo, new VariantesEnMemoria(Catalogo), repo,
            new CalculadoraDescuentos([new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()]),
            bus, new GeografiaEnMemoria(), TimeProvider.System);
        return (servicio, repo, bus);
    }

    // ── Caracterización: el pedido se envía entero ────────────────────────────────────

    [Fact]
    public void Enviar_un_pedido_mixto_cambia_el_estado_una_sola_vez()
    {
        var p = Mixto();
        var cambios = new List<(EstadoPedido, EstadoPedido)>();
        p.EstadoCambiado += (_, e) => cambios.Add((e.Anterior, e.Nuevo));

        Assert.True(p.Enviar().Exito);

        Assert.Equal(EstadoPedido.Enviado, p.Estado);
        Assert.Equal([(EstadoPedido.EnProceso, EstadoPedido.Enviado)], cambios);
        Assert.Equal("El pedido ya está Enviado: no acepta más líneas.", p.AgregarLinea(Bloc, 1).Error);
    }

    [Fact]
    public void Un_pedido_sin_enviar_se_cancela_y_uno_completado_no()
    {
        var sinEnviar = Mixto(931);
        Assert.True(sinEnviar.Cancelar().Exito);

        var completado = Mixto(932);
        completado.Enviar();
        completado.Completar();
        Assert.False(completado.Cancelar().Exito);
    }

    [Fact]
    public async Task EnviarAsync_publica_un_solo_PedidoEnviado_con_todas_las_lineas()
    {
        var (servicio, repo, bus) = Armar();
        var recibidos = new List<PedidoEnviado>();
        bus.Suscribir<PedidoEnviado>("prueba", (e, _) => { lock (recibidos) recibidos.Add(e); return Task.CompletedTask; });
        await repo.GuardarAsync(Mixto(933));

        Assert.True((await servicio.EnviarAsync(933)).Exito);
        await bus.EsperarInactivoAsync();

        var e = Assert.Single(recibidos);
        Assert.Equal([(22, 2), (1004, 1)], e.Variantes!);
    }

    [Fact]
    public void Una_liquidacion_toma_la_parte_de_la_galeria_cuando_el_pedido_entero_salio()
    {
        var p = Mixto(934);
        Assert.Contains("despachó", Liquidacion.Proponer(1, Galeria, [p]).Error);

        p.Enviar();
        Assert.Equal(189.99m, Assert.Single(Liquidacion.Proponer(1, Galeria, [p]).Valor!.Lineas).Subtotal.Monto);
    }
}
