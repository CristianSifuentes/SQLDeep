using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 18. La invariante más delicada del arte:
/// una obra única nunca está en dos pedidos activos, ni siquiera con muchos compradores a la vez.
/// </summary>
public class EjemplarTests
{
    private static readonly DateTimeOffset Inicio = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    // Ejemplos (no son datos de Musa): una acuarela original única y una foto en edición de 5.
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);
    private static readonly Variante Foto = new(1005, 15, "FOTO-001-ED5", "Fotografía Salar de Uyuni",
        new Dictionary<string, string> { ["edición"] = "numerada de 5, firmada" }, 599.99m, 5, PorEjemplar: true);
    private static readonly Ejemplar Unica = Ejemplar.Unico(5001, 1006);
    private static readonly IReadOnlyList<Ejemplar> EdicionDe5 = Ejemplar.Edicion(5101, 1005, 5);

    private static Pedido NuevoPedido(int id, string moneda = Dinero.MonedaBase) =>
        new(id, 8, 4, 4, new DateTime(2026, 12, 19), moneda: moneda);

    [Fact] // Caso más simple: lo de siempre es fungible
    public async Task Las_variantes_de_siempre_no_se_venden_por_ejemplar() =>
        Assert.All(await new VariantesEnMemoria(new CatalogoEnMemoria(TimeSpan.Zero)).VariantesAsync(), v => Assert.False(v.PorEjemplar));

    [Fact]
    public void Una_variante_por_ejemplar_no_se_vende_como_contador()
    {
        var r = NuevoPedido(1).AgregarLinea(Acuarela, 1);

        Assert.False(r.Exito);
        Assert.Contains("se vende por ejemplar", r.Error);
    }

    [Fact]
    public void El_mismo_ejemplar_no_entra_dos_veces_y_no_se_mezcla_con_otra_variante()
    {
        var pedido = NuevoPedido(2);

        Assert.True(pedido.AgregarEjemplar(Foto, EdicionDe5[2]).Exito);
        Assert.False(pedido.AgregarEjemplar(Foto, EdicionDe5[2]).Exito);
        Assert.False(pedido.AgregarEjemplar(Acuarela, EdicionDe5[0]).Exito);
        Assert.Equal("Fotografía Salar de Uyuni (edición: numerada de 5, firmada) · 3/5", Assert.Single(pedido.Lineas).Descripcion);
    }

    [Fact]
    public void Dos_ejemplares_de_la_misma_edicion_son_dos_lineas_de_cantidad_1()
    {
        var pedido = NuevoPedido(3);
        pedido.AgregarEjemplar(Foto, EdicionDe5[0]);
        pedido.AgregarEjemplar(Foto, EdicionDe5[1]);

        Assert.Equal(2, pedido.Lineas.Count);
        Assert.All(pedido.Lineas, l => Assert.Equal(1, l.Cantidad));
        Assert.Equal([5101, 5102], pedido.Lineas.Select(l => l.EjemplarId!.Value));
    }

    [Theory] // La carrera: muchos compradores a la vez por la obra única. Gana exactamente uno.
    [InlineData(2)]
    [InlineData(50)]
    [InlineData(200)]
    public async Task Una_obra_unica_la_aparta_un_solo_comprador(int compradores)
    {
        var servicio = new ServicioEjemplares(new ReservasEnMemoria(), new RelojManual(Inicio));
        var pedidos = Enumerable.Range(1, compradores).Select(i => NuevoPedido(i)).ToList();

        var resultados = await Task.WhenAll(pedidos.Select(p => Task.Run(() => servicio.Apartar(p, Acuarela, [Unica]))));

        Assert.Equal(1, resultados.Count(r => r.Exito));
        Assert.Equal(1, pedidos.Count(p => p.Lineas.Count == 1));
    }

    [Fact] // Una edición de 5 con 50 compradores: 5 ganadores, cada uno con un ejemplar distinto
    public async Task Una_edicion_de_5_tiene_exactamente_5_ganadores_distintos()
    {
        var servicio = new ServicioEjemplares(new ReservasEnMemoria(), new RelojManual(Inicio));
        var pedidos = Enumerable.Range(1, 50).Select(i => NuevoPedido(i)).ToList();

        var resultados = await Task.WhenAll(pedidos.Select(p => Task.Run(() => servicio.Apartar(p, Foto, EdicionDe5))));

        var ganadores = resultados.Where(r => r.Exito).Select(r => r.Valor!.EjemplarId).ToList();
        Assert.Equal(5, ganadores.Count);
        Assert.Equal(5, ganadores.Distinct().Count());
        Assert.All(resultados.Where(r => !r.Exito), r => Assert.Contains("agotada", r.Error));
    }

    [Fact] // Carrito abandonado: la reserva vence a los 15 minutos y otro la puede apartar
    public void Una_reserva_vencida_se_puede_volver_a_apartar()
    {
        var reloj = new RelojManual(Inicio);
        var servicio = new ServicioEjemplares(new ReservasEnMemoria(), reloj);

        Assert.True(servicio.Apartar(NuevoPedido(1), Acuarela, [Unica]).Exito);
        reloj.Avanzar(TimeSpan.FromMinutes(14));
        Assert.False(servicio.Apartar(NuevoPedido(2), Acuarela, [Unica]).Exito);
        reloj.Avanzar(TimeSpan.FromMinutes(2));
        Assert.True(servicio.Apartar(NuevoPedido(3), Acuarela, [Unica]).Exito);
    }

    [Fact] // Vendida no vence: confirmar la venta la saca de la competencia para siempre
    public void Una_venta_confirmada_no_vence()
    {
        var reloj = new RelojManual(Inicio);
        var servicio = new ServicioEjemplares(new ReservasEnMemoria(), reloj);
        var comprador = NuevoPedido(1);

        servicio.Apartar(comprador, Acuarela, [Unica]);
        Assert.True(servicio.ConfirmarVenta(comprador));
        reloj.Avanzar(TimeSpan.FromDays(365));

        Assert.False(servicio.Apartar(NuevoPedido(2), Acuarela, [Unica]).Exito);
    }

    [Fact] // Compensación: si el pedido rechaza el ejemplar, la reserva se libera
    public void Si_el_pedido_lo_rechaza_la_reserva_se_libera()
    {
        var reservas = new ReservasEnMemoria();
        var servicio = new ServicioEjemplares(reservas, new RelojManual(Inicio));

        var enPesos = servicio.Apartar(NuevoPedido(1, "CLP"), Acuarela, [Unica]);

        Assert.False(enPesos.Exito);
        Assert.Contains("no se mezclan monedas", enPesos.Error);
        Assert.Null(reservas.ApartadoPor(Unica.EjemplarId, Inicio));
        Assert.True(servicio.Apartar(NuevoPedido(2), Acuarela, [Unica]).Exito);
    }
}
