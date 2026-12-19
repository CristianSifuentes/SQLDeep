using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 31 · negociar una pieza ÚNICA. Primero la CARACTERIZACIÓN: hoy la negociación no sabe si la obra sigue
/// disponible, y el pedido rechaza un acuerdo sobre algo que se vende por ejemplar. Se escribieron antes del cambio.
/// </summary>
public class PiezaNegociadaTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);
    private static readonly Ejemplar Unica = Ejemplar.Unico(5001, 1006);

    private static Negociacion Negociar()
    {
        var n = Negociacion.Abrir(31, 8, Acuarela, Dinero.EnBase(330m), T0, TimeSpan.FromHours(48)).Valor!;
        n.Ofertar(Dinero.EnBase(300m), T0);
        n.Contraofertar(Dinero.EnBase(360m), T0.AddMinutes(5));
        n.Ofertar(Dinero.EnBase(345m), T0.AddMinutes(9));
        return n;
    }

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact] // La célula negocia sin saber si la obra sigue libre: eso no es asunto suyo
    public void Una_pieza_unica_se_negocia_y_se_acepta_como_cualquier_otra()
    {
        var acuerdo = Negociar().Aceptar(Parte.Vendedor, T0.AddMinutes(10));

        Assert.True(acuerdo.Exito);
        Assert.Equal(Dinero.EnBase(345m), acuerdo.Valor!.Precio);
    }

    [Fact] // El pedido no acepta el acuerdo por el camino de los fungibles
    public void El_pedido_rechaza_un_acuerdo_sobre_algo_que_se_vende_por_ejemplar()
    {
        var acuerdo = Negociar().Aceptar(Parte.Vendedor, T0.AddMinutes(10)).Valor!;

        var r = Pedido.EnLinea(901, 8, T0.DateTime).AgregarAcordado(Acuarela, acuerdo, T0.AddMinutes(11));

        Assert.False(r.Exito);
        Assert.Contains("ejemplar", r.Error);
    }

    [Fact] // Por el camino del ejemplar, el precio es el de lista
    public void AgregarEjemplar_usa_el_precio_de_lista()
    {
        var p = Pedido.EnLinea(902, 8, T0.DateTime);
        p.AgregarEjemplar(Acuarela, Unica);

        var linea = Assert.Single(p.Lineas);
        Assert.Equal((389.99m, (int?)5001, (int?)null), (linea.PrecioUnitario, linea.EjemplarId, linea.NegociacionId));
    }
}
