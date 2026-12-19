using System.Net;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E15_EnteExterno(IFuentePaises fuente, PaisesRestCountries enVivo) : IEscena
{
    public int Numero => 15;
    public string Titulo => "Llega un ente externo: hablar con quien no controlamos";
    public string Idea => "El proveedor entra por un puerto en NUESTRO idioma y un adaptador que traduce; su caída o su cambio son un Resultado, no una explosión.";
    public string Analogia => "Digestión: no pones la proteína de la vaca en tu músculo; la descompones en aminoácidos y fabricas la tuya. La membrana solo deja pasar lo traducido.";
    public (string, string) Entrevista => (
        "¿Cómo integras una API externa que no controlas?",
        "Puerto en mi idioma; adaptador anticorrupción cuyo DTO no sale de ahí; resiliencia en el borde (IHttpClientFactory: tiempo de espera, "
        + "reintentos solo en lecturas, circuit breaker; idempotencia en escrituras); caché o foto para lo que se usa en una venta; "
        + "pruebas con respuestas GRABADAS. Y antes, tamaño justo: a veces lo mejor es importar los datos y no llamar en tiempo de ejecución.");

    private const string EnVivo = "MUSA_PAISES_EN_VIVO";

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Lo que pasó el 2026-12-19 al preparar esta escena (R12 ocurrió de verdad)");
        Ui.Info("GET https://restcountries.com/v3.1/alpha/cl → 301 → files-03.restcountries.com/countries.00/legacy.json");
        Ui.Info("v1–v4 retiradas · la v5 exige cuenta y API key (Bearer) · plan gratuito: 1.000 peticiones al mes");
        Ui.Nota("Un cliente escrito contra la v3.1 dejó de funcionar sin un solo cambio nuestro. Por eso existe la capa anticorrupción.");

        Ui.Paso("1 · El adaptador REAL contra la respuesta GRABADA (sin red)");
        Mostrar("contrato grabado (deprecación)",
            await Adaptador(ProveedorSimulado.Grabado(ContratosGrabados.RestCountriesDeprecada)).ObtenerAsync("CL", ct));
        Mostrar("formato v3.1 reconstruido",
            await Adaptador(ProveedorSimulado.Grabado(ContratosGrabados.RestCountriesFormatoHistorico)).ObtenerAsync("CL", ct));
        Ui.Nota("«South America» entró y salió «América del Sur»: el idioma del proveedor no cruza la membrana.");

        Ui.Paso("2 · Todo lo que un proveedor le puede hacer a Musa: siempre un Resultado, nunca una excepción");
        (string Caso, ProveedorSimulado Proveedor, TimeSpan? Limite)[] casos =
        [
            ("caído", ProveedorSimulado.Caido(), null),
            ("lento (límite 200 ms)", ProveedorSimulado.Lento(TimeSpan.FromSeconds(3)), TimeSpan.FromMilliseconds(200)),
            ("HTTP 503", ProveedorSimulado.Responde(HttpStatusCode.ServiceUnavailable, ""), null),
            ("JSON roto", ProveedorSimulado.Responde(HttpStatusCode.OK, "<html>mantenimiento</html>"), null),
        ];
        foreach (var (caso, proveedor, limite) in casos)
            Mostrar(caso, await Adaptador(proveedor, limite).ObtenerAsync("CL", ct));

        Ui.Paso("3 · Composición: con respaldo, Musa ni se entera de que el proveedor cayó");
        var conRespaldo = new PaisesConRespaldo(Adaptador(ProveedorSimulado.Caido()), fuente);
        Mostrar("caído + respaldo", await conRespaldo.ObtenerAsync("CL", ct));

        Ui.Paso($"4 · Tamaño justo (DC17): la fuente oficial es «{fuente.Nombre}» → cero llamadas externas");
        foreach (var codigo in new[] { "AR", "CL", "EC" })
            Mostrar(codigo, await fuente.ObtenerAsync(codigo, ct));
        Ui.Nota("Los países casi no cambian: importarlos es el escalón 0. La API externa queda como enriquecimiento opcional.");

        Ui.Paso("5 · En vivo (opcional)");
        if (Environment.GetEnvironmentVariable(EnVivo) == "1")
            Mostrar("restcountries.com, con resiliencia estándar", await enVivo.ObtenerAsync("CL", ct));
        else
            Ui.Info($"Apagado. Con {EnVivo}=1 se llama al proveedor real por IHttpClientFactory + AddStandardResilienceHandler.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   IFuentePaises + DatosPais (Dominio), PaisesImportados (Datos), PaisesConRespaldo (Aplicación),");
        Ui.Ok("            PaisesRestCountries + ProveedorSimulado + 2 contratos (Salida), esta escena");
        Ui.Info("Ajustado:   Program.cs (registro con AddHttpClient + resiliencia) y el .csproj (paquete y contratos incrustados)");
        Ui.Ok("Sin tocar:  Pedido, Variante, ServicioPedidos, el bus y las escenas 1–14. Y el dominio sigue sin System.Net.Http");
    }

    private static PaisesRestCountries Adaptador(ProveedorSimulado proveedor, TimeSpan? limite = null) =>
        new(proveedor.Cliente(limite));

    private static void Mostrar(string caso, Resultado<DatosPais> r)
    {
        if (r.Exito)
        {
            var d = r.Valor!;
            Ui.Ok($"{caso,-28} {d.CodigoPais} · {d.Nombre} · {d.Continente} · monedas: {(d.Monedas.Count == 0 ? "—" : string.Join(", ", d.Monedas))} · origen: {d.Origen}");
        }
        else
            Ui.Mal($"{caso,-28} {r.Error}");
    }
}
