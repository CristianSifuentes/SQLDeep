using Musa.Catalogo.Application;
using Musa.Catalogo.Domain;
using Musa.Ribosoma;
using Musa.Ventas.Domain;

namespace Musa.Organismo.Tests;

/// <summary>Las reglas del ADN, sin base, sin HTTP, sin EF: milisegundos. Si una regla cambia, se rompe aquí primero.</summary>
public sealed class AdnTests
{
    private static Pedido PedidoConUnaLinea()
    {
        var p = Pedido.Iniciar(7, 8, 8, null, new DateTime(2024, 12, 1, 10, 30, 15, 999));
        p.AgregarLinea(21, 14.99m, 2);
        p.Confirmar();
        return p;
    }

    [Fact]
    public void El_pedido_mantiene_su_total_sincronizado_con_las_lineas()
    {
        var p = Pedido.Iniciar(7, 8, 8, "  ", DateTime.Now);
        p.AgregarLinea(21, 14.99m, 2);
        p.AgregarLinea(23, 24.99m, 3);
        Assert.Equal(104.95m, p.Total);
        Assert.Null(p.Notas);                                        // notas en blanco → NULL
    }

    [Fact]
    public void La_fecha_se_trunca_a_segundos_como_DATETIME2_0() =>
        Assert.Equal(new DateTime(2024, 12, 1, 10, 30, 15), PedidoConUnaLinea().FechaPedido);

    [Theory]
    [InlineData(new[] { 21 }, new[] { 0 }, "Pedido.CantidadInvalida")]
    [InlineData(new[] { 21, 21 }, new[] { 1, 2 }, "Pedido.ProductoRepetido")]
    [InlineData(new int[0], new int[0], "Pedido.SinLineas")]
    public void La_solicitud_invalida_se_rechaza_antes_de_tocar_el_stock(int[] productos, int[] cantidades, string codigo)
    {
        var r = Pedido.ValidarSolicitud([.. productos.Zip(cantidades)]);
        Assert.Equal(codigo, r.Error?.Codigo);
    }

    [Theory]
    [InlineData(new[] { AccionPedido.Enviar, AccionPedido.Completar }, EstadoPedido.Completado)]
    [InlineData(new[] { AccionPedido.Cancelar }, EstadoPedido.Cancelado)]
    [InlineData(new[] { AccionPedido.Enviar, AccionPedido.Cancelar }, EstadoPedido.Cancelado)]
    public void Las_transiciones_validas_llegan_a_su_estado(AccionPedido[] acciones, EstadoPedido final)
    {
        var p = PedidoConUnaLinea();
        foreach (var a in acciones) Assert.True(p.Avanzar(a).EsExito);
        Assert.Equal(final, p.Estado);
    }

    [Theory]
    [InlineData(AccionPedido.Completar)]                              // no se completa sin enviar
    public void Una_transicion_invalida_es_un_conflicto(AccionPedido accion)
    {
        var r = PedidoConUnaLinea().Avanzar(accion);
        Assert.Equal("Pedido.TransicionInvalida", r.Error?.Codigo);
    }

    [Fact]
    public void Un_pedido_completado_no_se_cancela_ni_devuelve_stock()
    {
        var p = PedidoConUnaLinea();
        p.Avanzar(AccionPedido.Enviar);
        p.Avanzar(AccionPedido.Completar);
        Assert.False(p.DevuelveStockAlCancelar);
        Assert.False(p.Avanzar(AccionPedido.Cancelar).EsExito);
    }

    [Fact]
    public void El_estado_viaja_a_la_base_con_el_texto_exacto()
    {
        foreach (var e in Enum.GetValues<EstadoPedido>())
            Assert.Equal(e, VentasErrores.DesdeTexto(VentasErrores.Texto(e)));   // ida y vuelta sin pérdida
        Assert.Equal("En proceso", VentasErrores.Texto(EstadoPedido.EnProceso));
    }

    [Fact]
    public void La_obra_no_reserva_mas_de_lo_que_tiene_y_avisa_al_agotarse()
    {
        var obra = Obra.Crear("pint-099", "Prueba", 1, 10m, 3).Valor;
        Assert.Equal("PINT-099", obra.Codigo);                          // el ADN normaliza el código
        Assert.Equal("Obra.StockInsuficiente", obra.Reservar(4).Error?.Codigo);
        Assert.True(obra.Reservar(3).EsExito);
        Assert.Equal(0, obra.Stock);
        Assert.Contains(obra.EventosDominio, e => e is StockAgotadoEnObra);
    }

    [Fact]
    public void Cambiar_el_precio_deja_una_senal_solo_si_cambia()
    {
        var obra = Obra.Crear("X-1", "Prueba", 1, 10m, 3).Valor;
        obra.CambiarPrecio(10.00m);
        Assert.Empty(obra.EventosDominio);                               // Precio es un record: 10 == 10.00
        obra.CambiarPrecio(12.5m);
        var e = Assert.IsType<PrecioCambiado>(Assert.Single(obra.EventosDominio));
        Assert.Equal((10m, 12.5m), (e.Anterior, e.Nuevo));
        Assert.Equal("Obra.PrecioNegativo", obra.CambiarPrecio(-1).Error?.Codigo);
    }

    [Fact]
    public void El_lector_de_CSV_respeta_comillas_y_comillas_dobles()
    {
        var lector = new LectorCsv("a,\"b, con coma\",\"dice \"\"hola\"\"\",  d  \r\n\r\n\"\",x\n");
        var campos = new List<string>();
        Assert.True(lector.LeerFila(campos));
        Assert.Equal(["a", "b, con coma", "dice \"hola\"", "d"], campos);
        Assert.True(lector.LeerFila(campos));                            // la línea en blanco se salta
        Assert.Equal(["", "x"], campos);
        Assert.Equal(3, lector.Linea);                                   // la 2 era la línea en blanco
        Assert.False(lector.LeerFila(campos));
    }

    [Fact]
    public void El_CSV_de_staging_se_valida_antes_de_tocar_la_base()
    {
        Assert.Equal("Csv.Encabezado", ImportarCatalogoHandler.Leer("Codigo,Nombre\nA,B").Error?.Codigo);
        Assert.Equal("Csv.CodigoRepetido", ImportarCatalogoHandler.Leer("CodigoProducto,NombreProducto,CategoriaID,Precio,Stock\nA-1,X,1,1.5,1\na-1,Y,1,2,2").Error?.Codigo);
        var ok = ImportarCatalogoHandler.Leer("CodigoProducto,NombreProducto,CategoriaID,Precio,Stock\nlib-005,\"Guayasamín, Obra Esencial\",6,19.99,120");
        Assert.Equal(new FilaCsv(2, "LIB-005", "Guayasamín, Obra Esencial", 6, 19.99m, 120), Assert.Single(ok.Valor));
    }

    [Theory]
    [InlineData("Vargas", 0)]
    [InlineData("Ñandú «ñ» 🎨", 2_147_483_647)]
    [InlineData("", -5)]
    public void El_cursor_keyset_ida_y_vuelta(string valor, int id)
    {
        var cursor = Cursor.Codificar(valor, id);
        Assert.DoesNotContain('+', cursor);                              // Base64Url: seguro en una URL sin escapar
        Assert.True(Cursor.TryDecodificar(cursor, out var v, out var i));
        Assert.Equal((valor, id), (v, i));
    }

    [Fact]
    public void El_cursor_largo_usa_el_ArrayPool_y_sigue_funcionando()
    {
        var largo = new string('x', 5_000);                              // > 256 bytes: no entra en el stackalloc
        Assert.True(Cursor.TryDecodificar(Cursor.Codificar(largo, 7), out var v, out var i));
        Assert.Equal((largo, 7), (v, i));
        Assert.False(Cursor.TryDecodificar("no-es-un-cursor!", out _, out _));
    }
}
