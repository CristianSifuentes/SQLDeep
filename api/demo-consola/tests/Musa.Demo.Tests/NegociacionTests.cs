using System.Reflection;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 23. Sin caracterización nueva: comprar a precio de lista sigue siendo
/// AgregarLinea, y las 105 pruebas anteriores no cambian.
/// </summary>
public class NegociacionTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
        new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: 2);
    private static Dinero D(decimal m) => Dinero.EnBase(m);

    private static Negociacion Abrir(int tope = 3) =>
        Negociacion.Abrir(1, 8, Enmarcada, D(160m), T0, TimeSpan.FromHours(48), tope).Valor!;

    [Fact]
    public void Una_negociacion_completa_produce_un_acuerdo()
    {
        var n = Abrir();
        Assert.True(n.Ofertar(D(140m), T0).Exito);
        Assert.True(n.Contraofertar(D(175m), T0.AddMinutes(5)).Exito);
        Assert.True(n.Ofertar(D(165m), T0.AddMinutes(9)).Exito);

        var acuerdo = n.Aceptar(Parte.Vendedor, T0.AddMinutes(10));

        Assert.True(acuerdo.Exito, acuerdo.Error);
        Assert.Equal(D(165m), acuerdo.Valor!.Precio);
        Assert.Equal(EstadoNegociacion.Aceptada, n.Estado);
        Assert.Equal(T0.AddMinutes(10) + Negociacion.VigenciaDelAcuerdo, acuerdo.Valor.Vence);
    }

    [Theory] // La membrana
    [InlineData(200)]  // más que la lista
    [InlineData(0)]
    [InlineData(-5)]
    public void Una_oferta_fuera_de_rango_se_rechaza(decimal monto) =>
        Assert.False(Abrir().Ofertar(D(monto), T0).Exito);

    [Fact]
    public void Nadie_ofrece_dos_veces_seguidas_ni_retrocede()
    {
        var n = Abrir();
        n.Ofertar(D(140m), T0);

        Assert.Contains("No es tu turno", n.Ofertar(D(150m), T0).Error);
        n.Contraofertar(D(175m), T0);
        Assert.Contains("No se retrocede", n.Ofertar(D(130m), T0).Error);
        n.Ofertar(D(150m), T0);
        Assert.Contains("No se retrocede", n.Contraofertar(D(180m), T0).Error);
    }

    [Fact] // El sistema valida contra el piso, sin revelarlo
    public void El_vendedor_no_puede_bajar_de_su_piso_y_el_piso_no_se_expone()
    {
        var n = Abrir();
        n.Ofertar(D(140m), T0);

        Assert.False(n.Contraofertar(D(150m), T0).Exito);   // bajo el piso de 160
        Assert.False(n.Aceptar(Parte.Vendedor, T0).Exito);  // aceptar 140 tampoco
        Assert.DoesNotContain("160", n.Contraofertar(D(150m), T0).Error);
        Assert.DoesNotContain(typeof(Negociacion).GetMembers(BindingFlags.Public | BindingFlags.Instance), m => m.Name.Contains("Piso"));
    }

    [Fact] // Tope de rondas: el sistema corta
    public void Al_llegar_al_tope_de_rondas_se_cierra_sin_acuerdo()
    {
        var n = Abrir(tope: 2);
        n.Ofertar(D(100m), T0); n.Contraofertar(D(185m), T0);
        n.Ofertar(D(110m), T0); n.Contraofertar(D(180m), T0);

        var tercera = n.Ofertar(D(120m), T0);

        Assert.Contains("tope de 2 rondas", tercera.Error);
        Assert.Equal(EstadoNegociacion.Cerrada, n.Estado);
        Assert.Null(n.Acuerdo);
    }

    [Fact]
    public void Una_negociacion_vence()
    {
        var n = Abrir();
        n.Ofertar(D(140m), T0);

        Assert.Contains("venció", n.Contraofertar(D(175m), T0.AddHours(49)).Error);
        Assert.Equal(EstadoNegociacion.Cerrada, n.Estado);
    }

    private static AcuerdoDePrecio Acordar()
    {
        var n = Abrir();
        n.Ofertar(D(165m), T0);
        return n.Aceptar(Parte.Vendedor, T0).Valor!;
    }

    [Fact] // El precio acordado entra al pedido como foto, y la comisión se calcula sobre él
    public void El_pedido_usa_el_precio_acordado_y_la_comision_sale_de_ahi()
    {
        var pedido = Pedido.EnLinea(901, 8, T0.DateTime);

        Assert.True(pedido.AgregarAcordado(Enmarcada, Acordar(), T0.AddHours(1)).Exito);

        var linea = Assert.Single(pedido.Lineas);
        Assert.Equal(165m, linea.PrecioUnitario);
        Assert.Equal(1, linea.NegociacionId);
        var galeria = new Vendedor(2, "Galería", 2, 0.20m);
        Assert.Equal(D(33m), galeria.ComisionSobre(pedido.SubPedidoDe(2)!.Subtotal));
    }

    [Fact]
    public void Un_acuerdo_ajeno_vencido_o_repetido_se_rechaza()
    {
        var acuerdo = Acordar();

        Assert.Contains("otro cliente", Pedido.EnLinea(902, 6, T0.DateTime).AgregarAcordado(Enmarcada, acuerdo, T0).Error);
        Assert.Contains("venció", Pedido.EnLinea(903, 8, T0.DateTime).AgregarAcordado(Enmarcada, acuerdo, T0.AddDays(2)).Error);
        var pedido = Pedido.EnLinea(904, 8, T0.DateTime);
        pedido.AgregarAcordado(Enmarcada, acuerdo, T0);
        Assert.Contains("ya se usó", pedido.AgregarAcordado(Enmarcada, acuerdo, T0).Error);
    }

    [Fact] // Caso más simple: sin acuerdo, todo sigue a precio de lista y no se mezcla con lo negociado
    public void Lista_y_acordado_son_lineas_distintas()
    {
        var pedido = Pedido.EnLinea(905, 8, T0.DateTime);
        pedido.AgregarAcordado(Enmarcada, Acordar(), T0);
        pedido.AgregarLinea(Enmarcada, 1);

        Assert.Equal([165m, 189.99m], pedido.Lineas.Select(l => l.PrecioUnitario));
    }
}
