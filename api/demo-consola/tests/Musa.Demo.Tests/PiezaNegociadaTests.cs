using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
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

    // ── Funciones de aptitud: aceptar es prometer, y no se promete lo que no se tiene ──

    private static (ServicioPiezaNegociada Servicio, ReservasEnMemoria Reservas) Armar()
    {
        var reservas = new ReservasEnMemoria();
        return (new ServicioPiezaNegociada(reservas, new AcuerdosEnMemoria()), reservas);
    }

    private static readonly DateTimeOffset Acepta = T0.AddMinutes(10);

    [Fact]
    public void Aceptar_aparta_la_obra_para_el_comprador_al_precio_acordado()
    {
        var (servicio, reservas) = Armar();
        var n = Negociar();

        var r = servicio.AceptarYApartar(n, Parte.Vendedor, [Unica], 931, Acepta);

        Assert.True(r.Exito, r.Error);
        var linea = Assert.Single(r.Valor!.Lineas);
        Assert.Equal((345m, (int?)5001, (int?)31), (linea.PrecioUnitario, linea.EjemplarId, linea.NegociacionId));
        Assert.Equal(EstadoNegociacion.Aceptada, n.Estado);
        Assert.Equal(931, reservas.ApartadoPor(5001, Acepta.AddHours(23))); // apartada mientras el acuerdo vive
    }

    [Fact] // Se vendió mientras negociaban: no se acepta, y la negociación sigue abierta
    public void Si_la_obra_ya_se_vendio_no_se_acepta()
    {
        var (servicio, reservas) = Armar();
        var n = Negociar();
        new ServicioEjemplares(reservas, new Salida.RelojManual(Acepta)).Apartar(Pedido.EnLinea(900, 6, T0.DateTime), Acuarela, [Unica]);

        var r = servicio.AceptarYApartar(n, Parte.Vendedor, [Unica], 932, Acepta);

        Assert.Contains("ya no está disponible", r.Error);
        Assert.Equal(EstadoNegociacion.Abierta, n.Estado);
        Assert.Equal(900, reservas.ApartadoPor(5001, Acepta));
    }

    [Fact] // La célula no acepta (bajo el piso): la obra se suelta
    public void Si_la_negociacion_no_acepta_la_obra_queda_libre()
    {
        var (servicio, reservas) = Armar();
        var n = Negociacion.Abrir(32, 8, Acuarela, Dinero.EnBase(330m), T0, TimeSpan.FromHours(48)).Valor!;
        n.Ofertar(Dinero.EnBase(300m), T0); // bajo el piso de 330

        var r = servicio.AceptarYApartar(n, Parte.Vendedor, [Unica], 933, Acepta);

        Assert.False(r.Exito);
        Assert.Null(reservas.ApartadoPor(5001, Acepta));
        Assert.Equal(EstadoNegociacion.Abierta, n.Estado);
    }

    [Fact] // Repetir la aceptación no suelta la reserva que ya existe
    public void Aceptar_dos_veces_no_suelta_la_obra()
    {
        var (servicio, reservas) = Armar();
        var n = Negociar();
        servicio.AceptarYApartar(n, Parte.Vendedor, [Unica], 934, Acepta);

        Assert.False(servicio.AceptarYApartar(n, Parte.Vendedor, [Unica], 934, Acepta).Exito);
        Assert.Equal(934, reservas.ApartadoPor(5001, Acepta));
    }

    [Theory] // La carrera: 100 compradores a precio de lista contra la galería que acepta una oferta. Una sola obra, un solo dueño.
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Entre_compradores_de_lista_y_la_aceptacion_gana_uno(int _)
    {
        var (servicio, reservas) = Armar();
        var lista = new ServicioEjemplares(reservas, new Salida.RelojManual(Acepta));
        var n = Negociar();

        var compras = Enumerable.Range(1, 100).Select(i => Task.Run(() => lista.Apartar(Pedido.EnLinea(10_000 + i, 6, T0.DateTime), Acuarela, [Unica]).Exito));
        var aceptar = Task.Run(() => servicio.AceptarYApartar(n, Parte.Vendedor, [Unica], 935, Acepta).Exito);
        var resultados = await Task.WhenAll(compras.Append(aceptar));

        Assert.Equal(1, resultados.Count(x => x));
        Assert.Equal(resultados[^1], n.Estado == EstadoNegociacion.Aceptada); // aceptó solo si ganó la obra
    }

    [Fact] // Si no paga en 24 h, la obra vuelve a la venta y el precio acordado ya no sirve
    public void El_acuerdo_y_la_reserva_vencen_juntos()
    {
        var (servicio, reservas) = Armar();
        var r = servicio.AceptarYApartar(Negociar(), Parte.Vendedor, [Unica], 936, Acepta).Valor!;
        var despues = Acepta + Negociacion.VigenciaDelAcuerdo + TimeSpan.FromMinutes(1);

        Assert.Null(reservas.ApartadoPor(5001, despues));
        Assert.Contains("venció", Pedido.EnLinea(937, 8, T0.DateTime)
            .AgregarEjemplarAcordado(Acuarela, Unica, new AcuerdoDePrecio(31, 8, 1006, Dinero.EnBase(345m), Acepta + Negociacion.VigenciaDelAcuerdo), despues).Error);
        Assert.Equal(345m, r.Total);
    }

    [Fact] // La membrana nueva
    public void AgregarEjemplarAcordado_rechaza_lo_que_no_corresponde()
    {
        var acuerdo = new AcuerdoDePrecio(31, 8, 1006, Dinero.EnBase(345m), Acepta.AddHours(24));
        var bloc = new Variante(22, 22, "MAT-003", "Bloc", Variante.SinAtributos, 22.99m, 180);
        var p = Pedido.EnLinea(938, 8, T0.DateTime);

        Assert.Contains("no se vende por ejemplar", p.AgregarEjemplarAcordado(bloc, Unica, acuerdo, Acepta).Error);
        Assert.Contains("otro cliente", Pedido.EnLinea(939, 6, T0.DateTime).AgregarEjemplarAcordado(Acuarela, Unica, acuerdo, Acepta).Error);
        Assert.True(p.AgregarEjemplarAcordado(Acuarela, Unica, acuerdo, Acepta).Exito);
        Assert.Contains("ya está en este pedido", p.AgregarEjemplarAcordado(Acuarela, Unica, acuerdo, Acepta).Error);
    }
}
