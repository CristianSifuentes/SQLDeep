using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 26 · R15, umbrales en moneda base. Primero la CARACTERIZACIÓN: los bordes exactos de hoy, en la moneda base.
/// Se escribieron antes del cambio; si alguna se pone roja, el cambio movió un umbral que ya funcionaba.
/// </summary>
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
}
