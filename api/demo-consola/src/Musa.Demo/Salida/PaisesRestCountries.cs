using System.Net.Http.Json;
using System.Text.Json;
using Musa.Demo.Dominio;

namespace Musa.Demo.Salida;

/// <summary>
/// Adaptador anticorrupción (DC15) escrito contra el contrato que conocíamos: REST Countries v3.1.
/// El 2026-12-19 esa versión respondió 301 → {"success": false, …, "code": "countries.version_deprecated"} (R12 ocurrió).
/// La v5 exige cuenta y API key; su forma no está grabada y aquí NO se adivina.
/// Reglas: el formato del proveedor no sale de esta clase; se leen solo los campos necesarios (lector tolerante);
/// lo que no se puede traducir es una Falla con su motivo, nunca un dato inventado.
/// </summary>
public sealed class PaisesRestCountries(HttpClient http) : IFuentePaises
{
    public string Nombre => "REST Countries v3.1";

    // Glosario: su "subregion" → nuestro "Continente" (los valores de la tabla Paises).
    private static readonly Dictionary<string, string> Continentes = new()
    {
        ["South America"] = "América del Sur", ["North America"] = "América del Norte", ["Central America"] = "América Central",
    };

    public async Task<Resultado<DatosPais>> ObtenerAsync(string codigoPais, CancellationToken ct = default)
    {
        JsonElement raiz;
        try
        {
            using var respuesta = await http.GetAsync($"v3.1/alpha/{Uri.EscapeDataString(codigoPais)}", ct);
            if (!respuesta.IsSuccessStatusCode) return Falla($"respondió HTTP {(int)respuesta.StatusCode}");
            raiz = await respuesta.Content.ReadFromJsonAsync<JsonElement>(ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return Falla("no respondió a tiempo"); }
        catch (HttpRequestException ex) { return Falla($"no se pudo conectar ({ex.Message})"); }
        catch (JsonException) { return Falla("devolvió algo que no es JSON"); }
        catch (Polly.ExecutionRejectedException ex) { return Falla($"la resiliencia cortó la llamada ({ex.GetType().Name})"); }

        return Traducir(raiz);
    }

    private Resultado<DatosPais> Traducir(JsonElement raiz)
    {
        // El sobre que trajo la deprecación: {"success": false, "errors": [{"code", "message"}]}
        if (raiz.ValueKind == JsonValueKind.Object && raiz.TryGetProperty("success", out var exito) && exito.ValueKind == JsonValueKind.False)
        {
            var codigo = raiz.TryGetProperty("errors", out var errores) && errores.ValueKind == JsonValueKind.Array && errores.GetArrayLength() > 0
                         && errores[0].TryGetProperty("code", out var c) ? c.GetString() : "sin código";
            return Falla($"rechazó la petición: {codigo}");
        }

        // El formato v3.1 que conocíamos: un arreglo con un país.
        if (raiz.ValueKind != JsonValueKind.Array || raiz.GetArrayLength() == 0)
            return Falla("respondió con una forma que este adaptador no conoce: hay que grabar el contrato nuevo");

        var p = raiz[0];
        var codigoPais = Texto(p, "cca2");
        var nombre = p.TryGetProperty("name", out var n) ? Texto(n, "common") : null;
        var subregion = Texto(p, "subregion");
        if (codigoPais is null || nombre is null) return Falla("falta cca2 o name.common");
        if (subregion is null || !Continentes.TryGetValue(subregion, out var continente))
            return Falla($"subregión «{subregion}» sin traducción: hay que ampliar el glosario");

        var monedas = p.TryGetProperty("currencies", out var m) && m.ValueKind == JsonValueKind.Object
            ? m.EnumerateObject().Select(x => x.Name).ToList()
            : [];
        return Resultado<DatosPais>.Ok(new DatosPais(codigoPais, nombre, continente, monedas, Nombre));
    }

    private static string? Texto(JsonElement e, string propiedad) =>
        e.TryGetProperty(propiedad, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private Resultado<DatosPais> Falla(string motivo) => Resultado<DatosPais>.Falla($"{Nombre} {motivo}");
}
