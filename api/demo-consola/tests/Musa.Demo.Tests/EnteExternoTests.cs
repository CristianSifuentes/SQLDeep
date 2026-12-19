using System.Net;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 15 (DC15–DC17): el contrato del proveedor, su caída y su cambio.
/// Ninguna prueba toca la red: el adaptador REAL corre sobre ProveedorSimulado y contratos grabados.
/// </summary>
public class EnteExternoTests
{
    private static readonly PaisesImportados Importados = new(new CatalogoEnMemoria(TimeSpan.Zero));

    private static PaisesRestCountries Adaptador(ProveedorSimulado p, TimeSpan? limite = null) => new(p.Cliente(limite));

    [Fact] // R12: la respuesta REAL grabada el 2026-12-19 cuando la v3.1 fue retirada
    public async Task El_contrato_grabado_de_la_deprecacion_es_una_falla_clara()
    {
        var r = await Adaptador(ProveedorSimulado.Grabado(ContratosGrabados.RestCountriesDeprecada)).ObtenerAsync("CL");

        Assert.False(r.Exito);
        Assert.Contains("countries.version_deprecated", r.Error);
    }

    [Fact] // Capa anticorrupción: su idioma entra, el nuestro sale
    public async Task El_formato_v31_se_traduce_a_nuestro_idioma()
    {
        var r = await Adaptador(ProveedorSimulado.Grabado(ContratosGrabados.RestCountriesFormatoHistorico)).ObtenerAsync("CL");

        Assert.True(r.Exito, r.Error);
        Assert.Equal(new DatosPais("CL", "Chile", "América del Sur", r.Valor!.Monedas, "REST Countries v3.1"), r.Valor);
        Assert.Equal(["CLP"], r.Valor.Monedas);
    }

    [Fact] // El glosario no se inventa: lo que no sabemos traducir es una falla con su motivo
    public async Task Una_subregion_sin_traduccion_no_se_inventa()
    {
        var json = ContratosGrabados.Leer(ContratosGrabados.RestCountriesFormatoHistorico).Replace("South America", "Polynesia");

        var r = await Adaptador(ProveedorSimulado.Responde(HttpStatusCode.OK, json)).ObtenerAsync("CL");

        Assert.False(r.Exito);
        Assert.Contains("Polynesia", r.Error);
    }

    [Fact] // Lector tolerante: campos nuevos del proveedor no rompen nada
    public async Task Un_campo_nuevo_del_proveedor_se_ignora()
    {
        var json = ContratosGrabados.Leer(ContratosGrabados.RestCountriesFormatoHistorico)
            .Replace("\"cca2\": \"CL\",", "\"cca2\": \"CL\", \"campoQueNoExistiaAyer\": {\"x\": 1},");

        Assert.True((await Adaptador(ProveedorSimulado.Responde(HttpStatusCode.OK, json)).ObtenerAsync("CL")).Exito);
    }

    public static TheoryData<string, Func<ProveedorSimulado>, int?> Fallas => new()
    {
        { "no se pudo conectar", ProveedorSimulado.Caido, null },
        { "no respondió a tiempo", () => ProveedorSimulado.Lento(TimeSpan.FromSeconds(5)), 100 },
        { "HTTP 503", () => ProveedorSimulado.Responde(HttpStatusCode.ServiceUnavailable, ""), null },
        { "no es JSON", () => ProveedorSimulado.Responde(HttpStatusCode.OK, "<html>mantenimiento</html>"), null },
        { "forma que este adaptador no conoce", () => ProveedorSimulado.Responde(HttpStatusCode.OK, "{\"data\": {}}"), null },
    };

    [Theory, MemberData(nameof(Fallas))] // Todo lo que el proveedor puede hacer es un Resultado, nunca una excepción
    public async Task Cualquier_falla_del_proveedor_es_un_resultado(string motivo, Func<ProveedorSimulado> proveedor, int? limiteMs)
    {
        var limite = limiteMs is int ms ? TimeSpan.FromMilliseconds(ms) : (TimeSpan?)null;

        var r = await Adaptador(proveedor(), limite).ObtenerAsync("CL");

        Assert.False(r.Exito);
        Assert.Contains(motivo, r.Error);
    }

    [Fact] // La cancelación del usuario NO se disfraza de "el proveedor tardó"
    public async Task La_cancelacion_del_usuario_se_respeta()
    {
        using var cancelar = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        var adaptador = Adaptador(ProveedorSimulado.Lento(TimeSpan.FromSeconds(5)));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => adaptador.ObtenerAsync("CL", cancelar.Token));
    }

    [Fact] // R13: la caída de un proveedor no rompe Musa
    public async Task Con_respaldo_el_proveedor_caido_no_se_nota()
    {
        var r = await new PaisesConRespaldo(Adaptador(ProveedorSimulado.Caido()), Importados).ObtenerAsync("CL");

        Assert.True(r.Exito, r.Error);
        Assert.Equal("América del Sur", r.Valor!.Continente);
        Assert.StartsWith("datos importados de Musa (porque REST Countries v3.1 no se pudo conectar", r.Valor.Origen);
    }

    [Fact] // DC17: la fuente oficial no llama a nadie
    public async Task Los_datos_importados_cubren_el_catalogo_sin_llamar_a_nadie()
    {
        var paises = await new CatalogoEnMemoria(TimeSpan.Zero).PaisesAsync();

        foreach (var p in paises)
        {
            var r = await Importados.ObtenerAsync(p.CodigoPais);
            Assert.True(r.Exito, r.Error);
            Assert.Equal(p.Continente, r.Valor!.Continente);
            Assert.NotEmpty(r.Valor.Monedas);
        }
        Assert.False((await Importados.ObtenerAsync("ZZ")).Exito);
    }

    [Fact] // Sin red de verdad: el proveedor simulado recibe exactamente la llamada que haría el real
    public async Task El_adaptador_llama_una_sola_vez_por_consulta()
    {
        var proveedor = ProveedorSimulado.Grabado(ContratosGrabados.RestCountriesFormatoHistorico);
        await Adaptador(proveedor).ObtenerAsync("CL");

        Assert.Equal(1, proveedor.Llamadas);
    }
}
