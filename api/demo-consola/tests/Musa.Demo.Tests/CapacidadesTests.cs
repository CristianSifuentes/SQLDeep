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

    // ── Funciones de aptitud de R6: las reglas preguntan por capacidad, el dato dice quién la tiene ──

    private static List<string> Cargos(CapacidadesPorCategoria capacidades, int categoriaId) =>
        [.. new CotizadorEnvio([new EmbalajeFragil(), new CertificadoAutenticidad()], capacidades).Cotizar(Envio(categoriaId)).Select(c => c.Cargo)];

    [Fact] // Una categoría NUEVA (EJEMPLO: 99 Vitrales) se vuelve frágil con un dato, sin tocar ninguna regla
    public void Una_categoria_nueva_es_fragil_agregando_un_dato()
    {
        var conVitrales = new CapacidadesPorCategoria(new Dictionary<int, IReadOnlySet<string>> { [99] = new HashSet<string> { Capacidad.Fragil } });

        Assert.Contains(Cargos(conVitrales, 99), c => c.StartsWith("Embalaje frágil"));
        Assert.DoesNotContain("Certificado de autenticidad", Cargos(conVitrales, 99));
    }

    [Fact] // La prueba de que la regla ya no mira el id: sin el dato, la Pintura (1) no paga embalaje
    public void Sin_el_dato_la_regla_no_reconoce_el_id()
    {
        var vacio = new CapacidadesPorCategoria(new Dictionary<int, IReadOnlySet<string>>());

        Assert.Empty(Cargos(vacio, 1));
    }

    [Fact] // Pedirle a una regla que decida sin capacidades es un error de programación: lanza
    public void Una_regla_sin_capacidades_lanza() =>
        Assert.Throws<InvalidOperationException>(() => new EmbalajeFragil().Aplica(Envio(1)));
}
