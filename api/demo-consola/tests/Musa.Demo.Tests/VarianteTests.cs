using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>Funciones de aptitud de la escena 14: lo nuevo funciona Y lo viejo sigue significando lo mismo.</summary>
public class VarianteTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    private static readonly VariantesEnMemoria Variantes = new(Catalogo);
    private static readonly DateTime Fecha = new(2026, 12, 19);

    private static async Task<Variante> VarianteAsync(int id) =>
        (await Variantes.VariantesAsync()).Single(v => v.VarianteId == id);

    [Fact]
    public async Task El_mensaje_viejo_produce_una_linea_cuya_variante_hereda_el_id()
    {
        var oleo = (await Catalogo.ProductosAsync()).Single(p => p.ProductoId == 1);
        var pedido = new Pedido(901, 1, 1, 1, Fecha);

        pedido.AgregarLinea(oleo, 1);

        var linea = Assert.Single(pedido.Lineas);
        Assert.Equal(1, linea.VarianteId);
        Assert.Equal(oleo.Precio, linea.PrecioUnitario);
    }

    [Fact]
    public async Task Dos_formatos_del_mismo_producto_son_dos_lineas()
    {
        var pedido = new Pedido(902, 1, 1, 1, Fecha);

        pedido.AgregarLinea(await VarianteAsync(22), 1);   // A4
        pedido.AgregarLinea(await VarianteAsync(1001), 1); // A3

        Assert.Equal(2, pedido.Lineas.Count);              // antes se habrían fusionado en una
        Assert.All(pedido.Lineas, l => Assert.Equal(22, l.ProductoId));
        Assert.Equal(22.99m + 34.99m, pedido.Subtotal);
    }

    [Fact]
    public async Task Mensaje_viejo_y_variante_heredada_son_la_misma_linea()
    {
        var bloc = (await Catalogo.ProductosAsync()).Single(p => p.ProductoId == 22);
        var pedido = new Pedido(903, 1, 1, 1, Fecha);

        pedido.AgregarLinea(bloc, 1);                    // como en las escenas 1 y 2
        pedido.AgregarLinea(await VarianteAsync(22), 2); // como en la escena 14

        Assert.Equal(3, Assert.Single(pedido.Lineas).Cantidad);
    }

    [Fact]
    public async Task La_linea_guarda_la_foto_de_la_variante()
    {
        var pedido = new Pedido(904, 1, 1, 1, Fecha);
        pedido.AgregarLinea(await VarianteAsync(1003), 1);

        Assert.Equal("Óleo Atardecer en los Andes (edición: lámina giclée A3)", Assert.Single(pedido.Lineas).Descripcion);
    }

    [Fact] // Invariantes de datos: lo que la futura tabla Variantes nunca puede romper
    public async Task El_catalogo_de_variantes_respeta_sus_invariantes()
    {
        var productos = await Catalogo.ProductosAsync();
        var variantes = await Variantes.VariantesAsync();

        Assert.All(productos, p => Assert.Contains(variantes, v => v.ProductoId == p.ProductoId)); // todo producto se puede vender
        Assert.All(variantes, v => Assert.Contains(productos, p => p.ProductoId == v.ProductoId)); // la FK: ninguna variante huérfana
        Assert.Equal(variantes.Count, variantes.Select(v => v.VarianteId).Distinct().Count());     // id único
        Assert.Equal(variantes.Count, variantes.Select(v => v.Sku).Distinct().Count());            // SKU único
        Assert.All(variantes.Where(v => !v.HeredaElId), v => Assert.True(v.VarianteId >= VariantesEnMemoria.PrimeraNueva));
        Assert.All(productos, p => Assert.Contains(variantes, v => v.VarianteId == p.ProductoId)); // el id viejo sigue vivo
    }

    [Fact]
    public async Task Inventario_descuenta_por_variante()
    {
        var inventario = new Inventario(Variantes);
        var a4 = await inventario.StockDeAsync(22);
        var a3 = await inventario.StockDeAsync(1001);

        await inventario.AlEnviarseUnPedido(new PedidoEnviado(1, 1, [(22, 2)], [(22, 1), (1001, 1)]), default);

        Assert.Equal(a4 - 1, await inventario.StockDeAsync(22));
        Assert.Equal(a3 - 1, await inventario.StockDeAsync(1001));
    }

    [Fact] // Lector tolerante: un evento publicado antes de la escena 14 (sin Variantes) se sigue entendiendo
    public async Task Inventario_entiende_el_evento_viejo()
    {
        var inventario = new Inventario(Variantes);
        var antes = await inventario.StockDeAsync(2);

        await inventario.AlEnviarseUnPedido(new PedidoEnviado(1, 1, [(2, 2)]), default);

        Assert.Equal(antes - 2, await inventario.StockDeAsync(2));
    }

    [Fact]
    public async Task El_caso_de_uso_vende_una_variante_nueva_al_precio_de_la_variante()
    {
        var servicio = new ServicioPedidos(Catalogo, Variantes, new PedidosEnMemoria(),
            new CalculadoraDescuentos([new DescuentoRegular()]), new BusEnMemoria(), new GeografiaEnMemoria(), TimeProvider.System);

        var r = await servicio.CrearAsync(new SolicitudPedido(8, 4, 4, [(1001, 2)]));

        Assert.True(r.Exito, r.Error);
        Assert.Equal(2 * 34.99m, r.Valor!.Subtotal);
        Assert.False((await servicio.CrearAsync(new SolicitudPedido(8, 4, 4, [(9999, 1)]))).Exito);
    }
}
