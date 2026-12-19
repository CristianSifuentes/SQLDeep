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
}
