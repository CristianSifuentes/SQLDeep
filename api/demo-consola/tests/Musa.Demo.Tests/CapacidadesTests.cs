using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 39 · R6, el envío decide por capacidades y no por ids de categoría. Primero la CARACTERIZACIÓN: qué cargos aplican
/// hoy a cada una de las 8 categorías de Musa. Se escribió antes del cambio y no puede moverse.
/// </summary>
public class CapacidadesTests
{
    private static readonly Pais Chile = new(2, "CL", "Chile", "América del Sur");

    private static ContextoEnvio Envio(int categoriaId) => new(new Producto(99, "X", "Obra de prueba", categoriaId, 100m, 1), Chile, Chile);

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Theory] // 1 Pintura · 2 Escultura · 3 Fotografía · 4 Materiales · 5 Cerámica · 6 Libros · 7 Grabado · 8 Ilustración
    [InlineData(1, true, true)]
    [InlineData(2, true, true)]
    [InlineData(3, false, true)]
    [InlineData(4, false, false)]
    [InlineData(5, true, false)]
    [InlineData(6, false, false)]
    [InlineData(7, false, false)]
    [InlineData(8, false, false)]
    public void Que_cargos_aplican_a_cada_categoria_hoy(int categoriaId, bool fragil, bool certificado)
    {
        var cargos = new CotizadorEnvio([new EmbalajeFragil(), new CertificadoAutenticidad()]).Cotizar(Envio(categoriaId)).Select(c => c.Cargo).ToList();

        Assert.Equal(fragil, cargos.Any(c => c.StartsWith("Embalaje frágil")));
        Assert.Equal(certificado, cargos.Contains("Certificado de autenticidad"));
    }
}
