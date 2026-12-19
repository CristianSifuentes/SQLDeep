using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 26 · R15, umbrales en moneda base. Primero la CARACTERIZACIÓN: los bordes exactos de hoy, en la moneda base.
/// Se escribieron antes del cambio; si alguna se pone roja, el cambio movió un umbral que ya funcionaba.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class UmbralesTests
{
    private static readonly Pais Chile = new(2, "CL", "Chile", "América del Sur");

    private static ContextoEnvio Envio(decimal precio, int categoriaId = 4) =>
        new(new Producto(99, "X", "Obra de prueba", categoriaId, precio, 1), Chile, Chile);

    // ── Caracterización: los bordes de hoy ───────────────────────────────────────────

    [Theory]
    [InlineData(1999.99, 0)]
    [InlineData(2000, 200)]
    [InlineData(2500, 250)]
    public void Corporativo_da_10_por_ciento_desde_2000(decimal subtotal, decimal esperado) =>
        Assert.Equal(esperado, new DescuentoCorporativo().Calcular(subtotal));

    [Theory]
    [InlineData(499.99, false)]
    [InlineData(500, true)]
    public void El_seguro_aplica_desde_500(decimal precio, bool aplica) =>
        Assert.Equal(aplica, new SeguroDeObra().Aplica(Envio(precio)));

    [Fact]
    public void Los_cargos_fijos_son_15_25_40_y_el_fragil_minimo_10()
    {
        var c = Envio(100m, categoriaId: 1);

        Assert.Equal(15m, new EnvioBase().Calcular(c));
        Assert.Equal(25m, new CertificadoAutenticidad().Calcular(c));
        Assert.Equal(40m, new EnvioInternacional().Calcular(c));
        Assert.Equal(10m, new EmbalajeFragil().Calcular(c));
    }

    // ── Funciones de aptitud de R15: un umbral dice su moneda y nunca se convierte solo ──

    [Fact] // Caso más simple: en la moneda base, el camino nuevo da lo mismo que el de siempre
    public void En_la_moneda_base_el_descuento_con_moneda_es_el_de_siempre()
    {
        IReglaDescuento[] reglas = [new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()];
        foreach (var r in reglas)
            foreach (var subtotal in new[] { 0m, 1999.99m, 2000m, 2500m })
                Assert.Equal(Dinero.EnBase(r.Calcular(subtotal)), r.Calcular(Dinero.EnBase(subtotal)).Valor);
    }

    [Fact] // El bug que R15 evita: 2,500 CLP (unos 3 USD) no llegan al umbral de 2,000 USD
    public void Corporativo_no_compara_pesos_contra_un_umbral_en_dolares()
    {
        var r = new DescuentoCorporativo().Calcular(new Dinero(2500m, "CLP"));

        Assert.False(r.Exito);
        Assert.Contains("no está definido en CLP", r.Error);
    }

    [Fact] // Un porcentaje no tiene moneda
    public void Un_porcentaje_se_calcula_en_cualquier_moneda() =>
        Assert.Equal(new Dinero(3200m, "CLP"), ((IReglaDescuento)new DescuentoPremium()).Calcular(new Dinero(64000m, "CLP")).Valor);

    [Theory] // Con el umbral definido por el negocio en CLP (EJEMPLO), la regla funciona en CLP
    [InlineData(1_799_999, 0)]
    [InlineData(1_800_000, 180_000)]
    public void Con_el_umbral_definido_en_CLP_corporativo_funciona_en_CLP(decimal subtotal, decimal esperado)
    {
        var regla = DescuentoCorporativo.ConUmbral(DescuentoCorporativo.DesdeBase.Con("CLP", 1_800_000m));

        Assert.Equal(new Dinero(esperado, "CLP"), regla.Calcular(new Dinero(subtotal, "CLP")).Valor);
        Assert.Equal(200m, regla.Calcular(2000m)); // y en USD sigue igual
    }

    [Fact]
    public void Un_umbral_es_inmutable_y_valida_la_moneda()
    {
        var conClp = DescuentoCorporativo.DesdeBase.Con("CLP", 1_800_000m);

        Assert.False(DescuentoCorporativo.DesdeBase.En("CLP").Exito); // el original no cambió
        Assert.True(conClp.En("CLP").Exito);
        Assert.Throws<ArgumentException>(() => conClp.Con("pesos", 1m));
    }

    [Fact]
    public void El_envio_se_cotiza_en_base_y_en_otra_moneda_falla_con_el_motivo()
    {
        var cotizador = new CotizadorEnvio([new EnvioBase(), new EnvioInternacional()]);

        Assert.Equal([("Envío base", Dinero.EnBase(15m))], cotizador.Cotizar(Envio(100m), "USD").Valor!);
        Assert.Contains("G11", cotizador.Cotizar(Envio(100m), "CLP").Error);
    }

    [Fact] // Lealtad con su tabla en CLP (EJEMPLO): 1 punto cada 90,000 CLP
    public async Task Lealtad_da_puntos_en_CLP_solo_si_el_negocio_lo_definio()
    {
        var conClp = ProgramaLealtad.ConUmbral(ProgramaLealtad.PuntoCadaBase.Con("CLP", 90_000m));
        var salida = await Capturar(() => conClp.AlCrearseUnPedido(new PedidoCreado(903, 2, 270_000m, null, "CLP"), default));

        Assert.Contains("+3 puntos al cliente 2", salida);
    }

    private static async Task<string> Capturar(Func<Task> accion)
    {
        var original = Console.Out;
        var escritor = new StringWriter();
        Console.SetOut(escritor);
        try { await accion(); }
        finally { Console.SetOut(original); }
        return escritor.ToString();
    }
}
