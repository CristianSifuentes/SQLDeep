using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 29 · un precio acordado se usa UNA vez. Primero la CARACTERIZACIÓN: lo que la membrana del pedido ya garantiza
/// y lo que no puede saber. Se escribieron antes del cambio y siguen siendo ciertas después: el límite es de la célula.
/// </summary>
public class AcuerdoUnicoTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva", Variante.SinAtributos, 189.99m, 3, VendedorId: 2);
    private static readonly AcuerdoDePrecio Acuerdo = new(1, 8, 1004, Dinero.EnBase(165m), T0.AddHours(24));

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact] // Dentro de un pedido, el acuerdo no se repite
    public void El_pedido_rechaza_el_mismo_acuerdo_dos_veces()
    {
        var p = Pedido.EnLinea(901, 8, T0.DateTime);

        Assert.True(p.AgregarAcordado(Enmarcada, Acuerdo, T0).Exito);
        Assert.Equal("Ese acuerdo ya se usó en este pedido.", p.AgregarAcordado(Enmarcada, Acuerdo, T0).Error);
    }

    [Fact] // El límite de la célula: un pedido no puede saber qué hay en OTRO pedido
    public void La_membrana_del_pedido_no_ve_los_otros_pedidos()
    {
        Assert.True(Pedido.EnLinea(902, 8, T0.DateTime).AgregarAcordado(Enmarcada, Acuerdo, T0).Exito);
        Assert.True(Pedido.EnLinea(903, 8, T0.DateTime).AgregarAcordado(Enmarcada, Acuerdo, T0).Exito);
    }

    // ── Funciones de aptitud: un acuerdo, una compra ─────────────────────────────────

    [Theory] // La carrera: muchos pedidos del mismo cliente a la vez con el mismo acuerdo. Gana uno.
    [InlineData(2)]
    [InlineData(200)]
    public async Task Entre_muchos_pedidos_a_la_vez_el_acuerdo_lo_usa_uno(int pedidos)
    {
        var servicio = new ServicioAcuerdos(new AcuerdosEnMemoria());
        var todos = Enumerable.Range(1, pedidos).Select(i => Pedido.EnLinea(1000 + i, 8, T0.DateTime)).ToList();

        var r = await Task.WhenAll(todos.Select(p => Task.Run(() => servicio.Usar(p, Enmarcada, Acuerdo, T0))));

        Assert.Equal(1, r.Count(x => x.Exito));
        Assert.Equal(1, todos.Count(p => p.Lineas.Count == 1));
        Assert.All(r.Where(x => !x.Exito), x => Assert.Contains("ya se usó en el pedido #", x.Error));
    }

    [Fact]
    public void El_mismo_pedido_tampoco_lo_usa_dos_veces_y_conserva_su_linea()
    {
        var registro = new AcuerdosEnMemoria();
        var servicio = new ServicioAcuerdos(registro);
        var p = Pedido.EnLinea(904, 8, T0.DateTime);

        Assert.True(servicio.Usar(p, Enmarcada, Acuerdo, T0).Exito);
        Assert.False(servicio.Usar(p, Enmarcada, Acuerdo, T0).Exito);

        Assert.Single(p.Lineas);
        Assert.Equal(904, registro.UsadoPor(Acuerdo.NegociacionId)); // el segundo intento no le quitó el acuerdo
    }

    [Fact] // Compensación: si el pedido lo rechaza, el acuerdo no queda tomado
    public void Si_el_pedido_lo_rechaza_el_acuerdo_queda_libre()
    {
        var registro = new AcuerdosEnMemoria();
        var servicio = new ServicioAcuerdos(registro);

        var deOtroCliente = servicio.Usar(Pedido.EnLinea(905, 6, T0.DateTime), Enmarcada, Acuerdo, T0);

        Assert.Contains("otro cliente", deOtroCliente.Error);
        Assert.Null(registro.UsadoPor(Acuerdo.NegociacionId));
        Assert.True(servicio.Usar(Pedido.EnLinea(906, 8, T0.DateTime), Enmarcada, Acuerdo, T0).Exito);
    }

    [Fact] // G12 provisional: cancelar devuelve el acuerdo; enviar no
    public void Cancelar_el_pedido_libera_su_acuerdo_y_enviarlo_no()
    {
        var registro = new AcuerdosEnMemoria();
        var servicio = new ServicioAcuerdos(registro);
        var cancelado = Pedido.EnLinea(907, 8, T0.DateTime);
        var enviado = Pedido.EnLinea(908, 8, T0.DateTime);
        var otro = new AcuerdoDePrecio(2, 8, 1004, Dinero.EnBase(170m), T0.AddHours(24));
        servicio.Usar(cancelado, Enmarcada, Acuerdo, T0);
        servicio.Usar(enviado, Enmarcada, otro, T0);

        enviado.Enviar();
        cancelado.Cancelar();

        Assert.Equal(0, servicio.LiberarDe(enviado));
        Assert.Equal(1, servicio.LiberarDe(cancelado));
        Assert.True(servicio.Usar(Pedido.EnLinea(909, 8, T0.DateTime), Enmarcada, Acuerdo, T0).Exito);
        Assert.False(servicio.Usar(Pedido.EnLinea(910, 8, T0.DateTime), Enmarcada, otro, T0).Exito);
    }
}
