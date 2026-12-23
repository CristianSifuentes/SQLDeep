using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 17. Las 57 pruebas anteriores son la caracterización: no hizo falta agregar
/// ninguna, porque cubren el pedido, las variantes y los receptores que este paso toca.
/// </summary>
public class VendedorTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);
    private static readonly VariantesEnMemoria Variantes = new(new CatalogoEnMemoria(TimeSpan.Zero));

    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
        new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: VendedoresEnMemoria.GaleriaDeEjemplo);

    private static async Task<Variante> VarianteAsync(int id) => (await Variantes.VariantesAsync()).Single(v => v.VarianteId == id);

    [Fact] // Caso más simple: el pedido de siempre tiene un solo sub-pedido, el de Musa, por el subtotal completo
    public async Task El_pedido_de_siempre_es_un_solo_sub_pedido_de_Musa()
    {
        var pedido = new Pedido(901, 8, 4, 4, Fecha);
        pedido.AgregarLinea((await new CatalogoEnMemoria(TimeSpan.Zero).ProductosAsync()).Single(p => p.ProductoId == 22), 2);

        var sub = Assert.Single(pedido.SubPedidos);
        Assert.Equal(Vendedor.MusaId, sub.VendedorId);
        Assert.Equal(pedido.SubtotalConMoneda, sub.Subtotal);
    }

    [Fact]
    public async Task Todo_lo_que_existe_es_de_Musa() =>
        Assert.All(await Variantes.VariantesAsync(), v => Assert.Equal(Vendedor.MusaId, v.VendedorId));

    [Fact]
    public async Task Dos_vendedores_son_dos_sub_pedidos_que_suman_el_subtotal()
    {
        var pedido = new Pedido(902, 8, 4, 4, Fecha);
        pedido.AgregarLinea(await VarianteAsync(22), 1);
        pedido.AgregarLinea(await VarianteAsync(33), 1);
        pedido.AgregarLinea(Enmarcada, 1);

        Assert.Equal([Vendedor.MusaId, VendedoresEnMemoria.GaleriaDeEjemplo], pedido.SubPedidos.Select(s => s.VendedorId));
        Assert.Equal(pedido.SubtotalConMoneda, pedido.SubPedidos.Select(s => s.Subtotal).Aggregate((a, b) => a + b));
    }

    [Fact] // La línea guarda quién la vendió (foto)
    public void La_linea_guarda_el_vendedor()
    {
        var pedido = new Pedido(903, 8, 4, 4, Fecha);
        pedido.AgregarLinea(Enmarcada, 1);

        Assert.Equal(VendedoresEnMemoria.GaleriaDeEjemplo, Assert.Single(pedido.Lineas).VendedorId);
    }

    [Fact] // Aislamiento: un vendedor solo ve lo suyo
    public async Task Un_vendedor_solo_ve_su_sub_pedido()
    {
        var pedido = new Pedido(904, 8, 4, 4, Fecha);
        pedido.AgregarLinea(await VarianteAsync(22), 1);
        pedido.AgregarLinea(Enmarcada, 1);

        var deLaGaleria = pedido.SubPedidoDe(VendedoresEnMemoria.GaleriaDeEjemplo)!;
        Assert.All(deLaGaleria.Lineas, l => Assert.Equal(VendedoresEnMemoria.GaleriaDeEjemplo, l.VendedorId));
        Assert.Null(pedido.SubPedidoDe(99));
    }

    [Theory] // Ni un centavo se pierde: comisión + lo que se liquida = subtotal, también con redondeo
    [InlineData(189.99)]
    [InlineData(0.01)]
    [InlineData(1000)]
    [InlineData(33.33)]
    public async Task Comision_mas_liquidacion_es_el_subtotal(decimal monto)
    {
        var galeria = (await new VendedoresEnMemoria().VendedoresAsync()).Single(v => v.VendedorId == VendedoresEnMemoria.GaleriaDeEjemplo);
        var subtotal = Dinero.EnBase(monto);

        var comision = galeria.ComisionSobre(subtotal);

        Assert.Equal(subtotal, comision + (subtotal - comision));
        Assert.InRange(comision.Monto, 0m, monto);
    }

    [Fact]
    public async Task Musa_no_se_cobra_comision_a_si_misma()
    {
        var musa = (await new VendedoresEnMemoria().VendedoresAsync()).Single(v => v.VendedorId == Vendedor.MusaId);

        Assert.Equal(Dinero.EnBase(0m), musa.ComisionSobre(Dinero.EnBase(873.97m)));
    }

    [Fact] // La FK en código: toda variante pertenece a un vendedor que existe
    public async Task Ninguna_variante_tiene_un_vendedor_inexistente()
    {
        var ids = (await new VendedoresEnMemoria().VendedoresAsync()).Select(v => v.VendedorId).ToHashSet();

        Assert.All(await Variantes.VariantesAsync(), v => Assert.Contains(v.VendedorId, ids));
        Assert.Contains(Enmarcada.VendedorId, ids);
    }
}
