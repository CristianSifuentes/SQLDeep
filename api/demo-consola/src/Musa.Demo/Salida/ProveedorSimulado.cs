using System.Net;
using System.Text;

namespace Musa.Demo.Salida;

/// <summary>
/// Un ente externo de mentira para la escena 15 y las pruebas: responde con un contrato grabado o falla a propósito.
/// Se enchufa DEBAJO del HttpClient, así el adaptador real corre su código completo sin tocar la red.
/// </summary>
public sealed class ProveedorSimulado(Func<CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
{
    public int Llamadas { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Llamadas++;
        return responder(ct);
    }

    public static ProveedorSimulado Grabado(string contrato) => Responde(HttpStatusCode.OK, ContratosGrabados.Leer(contrato));

    public static ProveedorSimulado Responde(HttpStatusCode estado, string cuerpo) =>
        new(_ => Task.FromResult(new HttpResponseMessage(estado) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") }));

    public static ProveedorSimulado Caido() =>
        new(_ => throw new HttpRequestException("Connection refused"));

    public static ProveedorSimulado Lento(TimeSpan demora) =>
        new(async ct => { await Task.Delay(demora, ct); return new HttpResponseMessage(HttpStatusCode.OK); });

    public HttpClient Cliente(TimeSpan? limite = null) =>
        new(this) { BaseAddress = new Uri("https://restcountries.com/"), Timeout = limite ?? TimeSpan.FromSeconds(5) };
}

/// <summary>Lee las respuestas grabadas incrustadas en el ensamblado (Salida/Contratos/*.json).</summary>
public static class ContratosGrabados
{
    public const string RestCountriesDeprecada = "restcountries-v3.1-deprecada.json";
    public const string RestCountriesFormatoHistorico = "restcountries-v3.1-formato-historico.json";

    public static string Leer(string archivo)
    {
        using var flujo = typeof(ContratosGrabados).Assembly.GetManifestResourceStream($"Contratos.{archivo}")
                          ?? throw new InvalidOperationException($"No existe el contrato grabado {archivo}.");
        using var lector = new StreamReader(flujo);
        return lector.ReadToEnd();
    }
}
