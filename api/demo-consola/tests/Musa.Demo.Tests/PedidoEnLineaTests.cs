using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 21 (R16). Sin caracterización nueva: las 91 anteriores crean pedidos con
/// sucursal y empleado y siguen en verde sin cambios, que es justo lo que había que conservar.
/// </summary>
public class PedidoEnLineaTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);

    private static ServicioPedidos Servicio(IRepositorioPedidos? repo = null) =>
        new(Catalogo, new VariantesEnMemoria(Catalogo), repo ?? new PedidosEnMemoria(),
            new CalculadoraDescuentos([new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()]),
            new BusEnMemoria(), new GeografiaEnMemoria(), TimeProvider.System);

    [Fact]
    public void El_pedido_de_siempre_es_de_mostrador()
    {
        var p = new Pedido(901, 8, 4, 4, Fecha);

        Assert.True(p.EsDeMostrador);
        Assert.Equal((4, 4), (p.SucursalId, p.EmpleadoId));
    }

    [Fact]
    public void Un_pedido_en_linea_no_tiene_sucursal_ni_empleado()
    {
        var p = Pedido.EnLinea(902, 8, Fecha);

        Assert.False(p.EsDeMostrador);
        Assert.Null(p.SucursalId);
        Assert.Null(p.EmpleadoId);
    }

    [Theory] // El CHECK en código: los dos o ninguno
    [InlineData(4, null)]
    [InlineData(null, 4)]
    public void Sucursal_y_empleado_van_juntos(int? sucursal, int? empleado) =>
        Assert.Throws<ArgumentException>(() => new Pedido(903, 8, sucursal, empleado, Fecha));

    [Fact]
    public async Task El_caso_de_uso_crea_pedidos_en_linea_y_rechaza_los_a_medias()
    {
        var servicio = Servicio();

        var enLinea = await servicio.CrearAsync(new SolicitudPedido(6, null, null, [(2, 1)]));
        var aMedias = await servicio.CrearAsync(new SolicitudPedido(6, 4, null, [(2, 1)]));

        Assert.True(enLinea.Exito, enLinea.Error);
        Assert.False(enLinea.Valor!.EsDeMostrador);
        Assert.False(aMedias.Exito);
        Assert.Contains("ninguno de los dos", aMedias.Error);
    }

    [Fact] // Función de aptitud: ningún pedido desaparece de un reporte
    public async Task El_reporte_por_sucursal_suma_todos_los_pedidos()
    {
        var repo = new PedidosEnMemoria();
        var servicio = Servicio(repo);
        await servicio.CrearAsync(new SolicitudPedido(8, 4, 4, [(22, 2)]));
        await servicio.CrearAsync(new SolicitudPedido(6, null, null, [(2, 1)]));
        var sucursales = await Catalogo.SucursalesAsync();

        var reporte = ReporteVentasPorSucursal.Calcular(repo.Todos(), sucursales);
        var interno = ReporteVentasPorSucursal.ConJoinInterno(repo.Todos(), sucursales);

        Assert.Equal(repo.Todos().Sum(p => p.Total), reporte.Sum(r => r.Total));
        Assert.Contains(reporte, r => r.Sucursal == ReporteVentasPorSucursal.EnLinea && r.Pedidos == 1);
        Assert.True(interno.Sum(r => r.Total) < repo.Todos().Sum(p => p.Total)); // el problema, fijado
    }

    [Fact] // Una galería en línea: sub-pedidos sin local
    public void Un_pedido_en_linea_puede_tener_varios_vendedores()
    {
        var p = Pedido.EnLinea(904, 8, Fecha);
        p.AgregarLinea(new Variante(22, 22, "MAT-003", "Bloc de Acuarela 300 g", Variante.SinAtributos, 22.99m, 180), 1);
        p.AgregarLinea(new Variante(1004, 33, "GRAB-001-GCA", "Xilografía Selva", Variante.SinAtributos, 189.99m, 3, VendedorId: 2), 1);

        Assert.Equal(2, p.SubPedidos.Count);
        Assert.False(p.EsDeMostrador);
    }
}
