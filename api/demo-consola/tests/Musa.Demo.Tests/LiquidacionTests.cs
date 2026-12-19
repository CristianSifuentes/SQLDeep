using Musa.Demo.Dominio;
using Musa.Demo.Liquidaciones;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 24. Mueve dinero de terceros, así que las invariantes son las del Plan FDE:
/// nada se paga sin una persona que firme, se paga en una vuelta posterior, nunca dos veces, y nada se pierde en silencio.
/// </summary>
public class LiquidacionTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);
    private static readonly Vendedor Galeria = new(2, "Galería", 2, 0.20m);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva", Variante.SinAtributos, 189.99m, 3, VendedorId: 2);
    private static readonly Variante Bloc = new(22, 22, "MAT-003", "Bloc de Acuarela 300 g", Variante.SinAtributos, 22.99m, 180);

    private static Pedido Despachado(int id, params Variante[] variantes)
    {
        var p = Pedido.EnLinea(id, 8, Fecha);
        foreach (var v in variantes) p.AgregarLinea(v, 1);
        p.Enviar();
        return p;
    }

    private static Liquidacion Propuesta(int id = 1) =>
        Liquidacion.Proponer(id, Galeria, [Despachado(901, Enmarcada, Bloc), Despachado(902, Enmarcada)]).Valor!;

    [Fact] // El sistema propone: solo la parte del vendedor, neto = subtotal − comisión, sin perder un centavo
    public void Proponer_toma_solo_lo_del_vendedor()
    {
        var l = Propuesta();

        Assert.Equal(2, l.Lineas.Count);
        Assert.All(l.Lineas, x => Assert.Equal(Dinero.EnBase(189.99m), x.Subtotal));
        Assert.Equal(Dinero.EnBase(2 * (189.99m - 38.00m)), l.Total);
        Assert.Equal(EstadoLiquidacion.Propuesta, l.Estado);
    }

    [Fact]
    public void No_se_liquida_lo_que_no_se_despacho()
    {
        var sinEnviar = Pedido.EnLinea(903, 8, Fecha);
        sinEnviar.AgregarLinea(Enmarcada, 1);

        Assert.Contains("despachó", Liquidacion.Proponer(1, Galeria, [sinEnviar]).Error);
    }

    [Theory] // El humano firma
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("sistema")]
    [InlineData("Sistema")]
    public void Solo_una_persona_con_nombre_aprueba(string persona) =>
        Assert.False(Propuesta().Aprobar(persona).Exito);

    [Fact]
    public void Nunca_se_paga_algo_que_nadie_firmo() =>
        Assert.False(Propuesta().MarcarPagada("TRX-0001").Exito);

    [Fact] // Aprobar encola, pero NO paga en el mismo paso
    public void Aprobar_encola_la_orden_sin_llamar_a_la_pasarela()
    {
        var pasarela = new PasarelaPagosSimulada();
        var servicio = new ServicioLiquidaciones(pasarela, new LibroMayor());
        servicio.Registrar(Propuesta());

        Assert.True(servicio.Aprobar(1, "Ana (Finanzas)").Exito);

        Assert.Single(servicio.Pendientes);
        Assert.Equal(0, pasarela.Transferencias);
    }

    [Fact] // La vuelta posterior paga, marca y asienta
    public async Task La_vuelta_posterior_paga_una_vez_y_asienta()
    {
        var pasarela = new PasarelaPagosSimulada();
        var libro = new LibroMayor();
        var servicio = new ServicioLiquidaciones(pasarela, libro);
        var l = Propuesta();
        servicio.Registrar(l);
        servicio.Aprobar(1, "Ana (Finanzas)");

        Assert.Equal(1, await servicio.ProcesarBandejaAsync());
        Assert.Equal(0, await servicio.ProcesarBandejaAsync()); // correr la vuelta otra vez no hace nada

        Assert.Equal(EstadoLiquidacion.Pagada, l.Estado);
        Assert.Equal(1, pasarela.Transferencias);
        Assert.Equal(l.Total, libro.SaldoDe(2, "USD"));
    }

    [Fact] // La trampa clásica: la pasarela cobra y no responde. El reintento con la misma clave NO paga dos veces.
    public async Task Un_reintento_tras_un_tiempo_agotado_no_paga_dos_veces()
    {
        var pasarela = new PasarelaPagosSimulada { CobrarSinResponder = true };
        var libro = new LibroMayor();
        var servicio = new ServicioLiquidaciones(pasarela, libro);
        var l = Propuesta();
        servicio.Registrar(l);
        servicio.Aprobar(1, "Ana (Finanzas)");

        Assert.Equal(0, await servicio.ProcesarBandejaAsync()); // tiempo agotado: queda pendiente
        Assert.Equal(1, await servicio.ProcesarBandejaAsync()); // reintento: la pasarela reconoce la clave

        Assert.Equal(1, pasarela.Transferencias);
        Assert.Single(libro.Movimientos);
        Assert.Equal(EstadoLiquidacion.Pagada, l.Estado);
    }

    [Fact] // R19: lo que falla demasiadas veces no se pierde ni se reintenta para siempre
    public async Task Tras_tres_fallas_la_orden_va_a_mensajes_muertos()
    {
        var pasarela = new PasarelaPagosSimulada { FallarProximas = 10 };
        var servicio = new ServicioLiquidaciones(pasarela, new LibroMayor());
        var l = Propuesta();
        servicio.Registrar(l);
        servicio.Aprobar(1, "Ana (Finanzas)");

        for (var i = 0; i < ServicioLiquidaciones.MaxIntentos; i++) await servicio.ProcesarBandejaAsync();

        Assert.Empty(servicio.Pendientes);
        Assert.Contains("3 intentos", Assert.Single(servicio.MensajesMuertos).Motivo);
        Assert.Equal(EstadoLiquidacion.Aprobada, l.Estado); // firmada, no pagada: la ve una persona
    }

    [Fact] // El libro solo agrega: corregir es reversar, nunca editar
    public void Un_error_se_corrige_con_un_reverso()
    {
        var libro = new LibroMayor();
        var malo = new Movimiento(2, Dinero.EnBase(100m), "Pago con concepto equivocado", "TRX-0009");
        libro.Registrar(malo);

        libro.Reversar(malo, "concepto equivocado");
        libro.Registrar(malo with { Concepto = "Pago de la liquidación #9" });

        Assert.Equal(3, libro.Movimientos.Count);
        Assert.Equal(Dinero.EnBase(100m), libro.SaldoDe(2, "USD"));
    }

    [Fact] // Arquitectura: el núcleo de Liquidaciones no habla con la consola ni con HTTP
    public void El_modulo_liquidaciones_no_depende_de_la_consola_ni_de_http()
    {
        var modulo = typeof(Liquidacion).Assembly.GetTypes().Where(t => t.Namespace == typeof(Liquidacion).Namespace);

        var violaciones = (from tipo in modulo
                           from usado in NucleoLimpioTests.Referencias(tipo)
                           where usado == typeof(Ui) || usado == typeof(Console) || usado.Namespace?.StartsWith("System.Net.Http") == true
                           select $"{NucleoLimpioTests.RaizDe(tipo).Name} → {usado.Name}").Distinct().ToList();

        Assert.True(violaciones.Count == 0, string.Join("\n", violaciones));
    }
}
