using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud del comportamiento ACTUAL (pruebas de caracterización).
/// Se escribieron ANTES de introducir Variante y fijan lo que el demo ya hacía:
/// si alguna se pone roja después de un cambio, el cambio rompió algo que ya funcionaba.
/// Los números salen de la salida real de las escenas, no de cálculos hechos aquí.
/// </summary>
public class ComportamientoActualTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    private static readonly DateTime Fecha = new(2026, 12, 19);

    private static async Task<Producto> ProductoAsync(int id) =>
        (await Catalogo.ProductosAsync()).Single(p => p.ProductoId == id);

    [Fact] // Escena 1: la membrana rechaza los mensajes que rompen las reglas
    public async Task Pedido_rechaza_mensajes_invalidos()
    {
        var pedido = new Pedido(901, 1, 1, 1, Fecha);

        Assert.True(pedido.AgregarLinea(await ProductoAsync(1), 1).Exito);
        Assert.False(pedido.AgregarLinea(await ProductoAsync(22), -2).Exito);
        Assert.True(pedido.Enviar().Exito);
        Assert.False(pedido.AgregarLinea(await ProductoAsync(33), 1).Exito);
        Assert.True(pedido.Completar().Exito);
        Assert.False(pedido.Cancelar().Exito);
    }

    [Fact] // Escena 2: dos blocs de acuarela
    public async Task Dos_blocs_suman_lo_mismo_que_en_la_escena_2()
    {
        var pedido = new Pedido(902, 8, 4, 4, Fecha);
        pedido.AgregarLinea(await ProductoAsync(22), 2);

        Assert.Equal(45.98m, pedido.Subtotal);
    }

    [Fact] // Escena 1: la misma pieza dos veces es UNA línea con más cantidad
    public async Task Agregar_la_misma_pieza_dos_veces_acumula_cantidad()
    {
        var pedido = new Pedido(903, 1, 1, 1, Fecha);
        var bloc = await ProductoAsync(22);
        pedido.AgregarLinea(bloc, 1);
        pedido.AgregarLinea(bloc, 3);

        var linea = Assert.Single(pedido.Lineas);
        Assert.Equal(4, linea.Cantidad);
        Assert.Equal(bloc.Precio, linea.PrecioUnitario);
    }

    [Theory] // Escena 4 · Liskov: toda regla registrada cumple 0 ≤ descuento ≤ subtotal
    [InlineData(0)]
    [InlineData(45.98)]
    [InlineData(1999.99)]
    [InlineData(2000)]
    [InlineData(3000)]
    public void Toda_regla_de_descuento_respeta_su_contrato(decimal subtotal)
    {
        IReglaDescuento[] reglas = [new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()];

        Assert.All(reglas, r => Assert.InRange(r.Calcular(subtotal), 0m, subtotal));
    }

    [Fact] // Escena 4: la promo mal hecha compila, pero la célula la rechaza
    public async Task La_promo_que_viola_Liskov_es_rechazada_por_el_pedido()
    {
        var pedido = new Pedido(904, 1, 1, 1, Fecha);
        pedido.AgregarLinea(await ProductoAsync(12), 1); // Piedra Pachamama $249.99

        Assert.False(pedido.AplicarDescuento(new PromoMalHecha().Calcular(pedido.Subtotal)).Exito);
    }

    [Fact] // Escena 8: el caso de uso completo, con descuento Premium
    public async Task Crear_pedido_da_el_mismo_total_que_la_escena_8()
    {
        // Escena 14 cambió el ARMADO (el servicio ahora recibe ILectorVariantes), no la expectativa: los Assert son los de antes.
        var servicio = new ServicioPedidos(Catalogo, new VariantesEnMemoria(Catalogo), new PedidosEnMemoria(),
            new CalculadoraDescuentos([new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()]),
            new BusEnMemoria(), new GeografiaEnMemoria(), TimeProvider.System);

        var r = await servicio.CrearAsync(new SolicitudPedido(6, 5, 5, [(2, 2), (33, 1)]));

        Assert.True(r.Exito, r.Error);
        Assert.Equal(201, r.Valor!.PedidoId);
        Assert.Equal(919.97m, r.Valor.Subtotal);
        Assert.Equal(873.97m, r.Valor.Total);
    }

    [Theory] // Escena 11: las mismas cotizaciones de envío
    [InlineData(1, 3, 2, 206.50)]
    [InlineData(22, 4, 8, 15.00)]
    [InlineData(24, 1, 94, 64.50)]
    public async Task Cotizar_envio_da_lo_mismo_que_la_escena_11(int productoId, int sucursalId, int clienteId, decimal esperado)
    {
        var sucursal = (await Catalogo.SucursalesAsync()).Single(s => s.SucursalId == sucursalId);
        var cliente = (await Catalogo.ClientesAsync()).Single(c => c.ClienteId == clienteId);
        var paises = (await Catalogo.PaisesAsync()).ToDictionary(p => p.PaisId);
        var cotizador = new CotizadorEnvio([new EnvioBase(), new EmbalajeFragil(), new SeguroDeObra(),
                                            new CertificadoAutenticidad(), new EnvioInternacional()]);

        var lineas = cotizador.Cotizar(new ContextoEnvio(await ProductoAsync(productoId), paises[sucursal.PaisId], paises[cliente.PaisId]));

        Assert.Equal(esperado, lineas.Sum(l => l.Monto));
    }

    [Fact] // Escena 13: un ciclo nunca llega a ser un Organigrama
    public void El_organigrama_rechaza_ciclos()
    {
        Empleado[] empleados = [new(1, "Carlos", "García", 1, "Gerente"), new(2, "María", "López", 2, "Jefe de Ventas")];

        var r = Organigrama.Crear(empleados, [new RelacionJefe(1, 2), new RelacionJefe(2, 1)]);

        Assert.False(r.Exito);
        Assert.StartsWith("Ciclo", r.Error);
    }
}
