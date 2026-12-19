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

    // ── Funciones de aptitud de R17: cada vendedor despacha lo suyo ────────────────────

    [Fact] // Caso más simple: con un solo vendedor, enviar su parte ES enviar el pedido
    public void Con_un_solo_vendedor_enviar_su_parte_es_enviar_el_pedido()
    {
        var p = Pedido.EnLinea(940, 8, Fecha);
        p.AgregarLinea(Bloc, 1);
        var cambios = 0;
        p.EstadoCambiado += (_, _) => cambios++;

        Assert.True(p.EnviarSubPedido(Vendedor.MusaId).Exito);

        Assert.Equal(EstadoPedido.Enviado, p.Estado);
        Assert.Equal(1, cambios);
    }

    [Fact]
    public void La_galeria_despacha_primero_y_el_pedido_sigue_en_proceso()
    {
        var p = Mixto(941);
        var cambios = new List<EstadoPedido>();
        p.EstadoCambiado += (_, e) => cambios.Add(e.Nuevo);

        Assert.True(p.EnviarSubPedido(Galeria.VendedorId).Exito);

        Assert.Equal(EstadoPedido.EnProceso, p.Estado);
        Assert.True(p.EnviadoEnParte);
        Assert.Equal(EstadoPedido.Enviado, p.SubPedidoDe(Galeria.VendedorId)!.Estado);
        Assert.Equal(EstadoPedido.EnProceso, p.SubPedidoDe(Vendedor.MusaId)!.Estado);
        Assert.Empty(cambios); // quien escuchaba "el pedido cambió de estado" no se entera de nada todavía

        Assert.True(p.EnviarSubPedido(Vendedor.MusaId).Exito);
        Assert.Equal(EstadoPedido.Enviado, p.Estado);
        Assert.Equal([EstadoPedido.Enviado], cambios);
    }

    [Fact] // La membrana: lo que salió no se toca
    public void Un_pedido_enviado_en_parte_no_acepta_cambios_ni_se_cancela_entero()
    {
        var p = Mixto(942);
        p.EnviarSubPedido(Galeria.VendedorId);

        Assert.Equal("Ya salió parte del pedido: no acepta más líneas.", p.AgregarLinea(Bloc, 1).Error);
        Assert.False(p.AplicarDescuento(1m).Exito);
        Assert.Contains("reembolso parcial", p.Cancelar().Error);
        Assert.Contains("ya está Enviado", p.EnviarSubPedido(Galeria.VendedorId).Error);
        Assert.Contains("no tiene nada", p.EnviarSubPedido(99).Error);
    }

    [Fact] // El mensaje de siempre despacha lo que falte
    public void Enviar_despues_de_una_parte_despacha_el_resto()
    {
        var p = Mixto(943);
        p.EnviarSubPedido(Galeria.VendedorId);

        Assert.True(p.Enviar().Exito);
        Assert.All(p.SubPedidos, s => Assert.Equal(EstadoPedido.Enviado, s.Estado));

        p.Completar();
        Assert.All(p.SubPedidos, s => Assert.Equal(EstadoPedido.Completado, s.Estado));
    }

    [Fact] // Lo que R17 destraba: la galería cobra cuando sale LO SUYO, sin esperar a Musa
    public void La_galeria_se_liquida_cuando_sale_su_parte()
    {
        var soloMusa = Mixto(944);
        soloMusa.EnviarSubPedido(Vendedor.MusaId);
        Assert.Contains("despachó", Liquidacion.Proponer(1, Galeria, [soloMusa]).Error);

        var soloGaleria = Mixto(945);
        soloGaleria.EnviarSubPedido(Galeria.VendedorId);
        var l = Liquidacion.Proponer(1, Galeria, [soloGaleria]);
        Assert.True(l.Exito);
        Assert.Equal(189.99m, Assert.Single(l.Valor!.Lineas).Subtotal.Monto);
    }

    [Fact]
    public void Lo_cancelado_no_se_liquida()
    {
        var p = Mixto(946);
        p.Cancelar();

        Assert.All(p.SubPedidos, s => Assert.Equal(EstadoPedido.Cancelado, s.Estado));
        Assert.Contains("despachó", Liquidacion.Proponer(1, Galeria, [p]).Error);
    }

    [Fact] // Hormonas: una nueva por parte; la de siempre, una sola vez y solo al final
    public async Task Cada_parte_publica_su_hormona_y_PedidoEnviado_sale_una_vez_al_final()
    {
        var (servicio, repo, bus) = Armar();
        var partes = new List<SubPedidoEnviado>();
        var enteros = new List<PedidoEnviado>();
        bus.Suscribir<SubPedidoEnviado>("prueba", (e, _) => { lock (partes) partes.Add(e); return Task.CompletedTask; });
        bus.Suscribir<PedidoEnviado>("prueba", (e, _) => { lock (enteros) enteros.Add(e); return Task.CompletedTask; });
        await repo.GuardarAsync(Mixto(947));

        Assert.True((await servicio.EnviarSubPedidoAsync(947, Galeria.VendedorId)).Exito);
        await bus.EsperarInactivoAsync();
        Assert.Equal([(1004, 1)], Assert.Single(partes).Variantes);
        Assert.Empty(enteros);

        Assert.True((await servicio.EnviarSubPedidoAsync(947, Vendedor.MusaId)).Exito);
        await bus.EsperarInactivoAsync();
        Assert.Equal([Galeria.VendedorId, Vendedor.MusaId], partes.Select(e => e.VendedorId));
        Assert.Equal([(22, 2), (1004, 1)], Assert.Single(enteros).Variantes!);
    }

    [Fact]
    public async Task EnviarAsync_avisa_una_parte_por_vendedor()
    {
        var (servicio, repo, bus) = Armar();
        var partes = new List<int>();
        bus.Suscribir<SubPedidoEnviado>("prueba", (e, _) => { lock (partes) partes.Add(e.VendedorId); return Task.CompletedTask; });
        await repo.GuardarAsync(Mixto(948));

        await servicio.EnviarAsync(948);
        await bus.EsperarInactivoAsync();

        Assert.Equal([Vendedor.MusaId, Galeria.VendedorId], partes.Order());
    }
}
