using System.Diagnostics;
using Musa.Contratos;

namespace Musa.Plataforma;

/// <summary>
/// Escena 42 · observabilidad: seguir un pedido de punta a punta, también entre procesos. Usa lo que .NET ya trae
/// (System.Diagnostics.Activity, la base de OpenTelemetry) y el estándar W3C «traceparent», que viaja en los ENCABEZADOS de
/// cada transporte, no en el cuerpo: el contrato dice qué pasó; la traza, por dónde pasó.
///
/// Sin nadie que escuche (un ActivityListener o un exportador de OpenTelemetry), StartActivity devuelve null y nada cuesta:
/// por eso el demo se ve igual que antes. Los nombres de los atributos siguen las convenciones de mensajería de OpenTelemetry
/// (messaging.*); los propios de Musa llevan el prefijo musa.*.
/// </summary>
public static class Trazas
{
    public const string Nombre = "Musa";
    public const string Encabezado = "traceparent";
    public static readonly ActivitySource Fuente = new(Nombre, "1.0.0");

    /// <summary>El «traceparent» W3C de la actividad actual (00-traza-tramo-banderas), o null si no hay traza.</summary>
    public static string? Exportar() =>
        Activity.Current is { IdFormat: ActivityIdFormat.W3C } a ? a.Id : null;

    public static ActivityContext Importar(string? traceparent) =>
        ActivityContext.TryParse(traceparent, null, out var c) ? c : default;

    public static Activity? Publicar(object evento, string sistema)
    {
        var a = Fuente.StartActivity($"publicar {evento.GetType().Name}", ActivityKind.Producer);
        return Etiquetar(a, evento, sistema, "publish");
    }

    public static Activity? Procesar(string receptor, object evento, ActivityContext padre, string sistema)
    {
        var a = Fuente.StartActivity($"{receptor} procesa {evento.GetType().Name}", ActivityKind.Consumer, padre);
        a?.SetTag("messaging.consumer.group.name", receptor);
        return Etiquetar(a, evento, sistema, "process");
    }

    /// <summary>Un intento fallido queda como evento dentro del tramo: la traza cuenta los reintentos sin inventar tramos.</summary>
    public static void Fallo(Activity? a, int intento, Exception ex) =>
        a?.AddEvent(new ActivityEvent("intento fallido", tags: new ActivityTagsCollection { ["musa.intento"] = intento, ["exception.message"] = ex.Message }));

    public static void Resultado(Activity? a, string resultado, string? error = null)
    {
        a?.SetTag("musa.resultado", resultado);
        if (error is not null) a?.SetStatus(ActivityStatusCode.Error, error);
    }

    private static Activity? Etiquetar(Activity? a, object evento, string sistema, string operacion)
    {
        if (a is null) return null;
        a.SetTag("messaging.system", sistema).SetTag("messaging.operation.type", operacion)
         .SetTag("messaging.destination.name", evento.GetType().Name);
        if (evento is IHormona h) a.SetTag("messaging.message.id", h.EventoId.ToString());
        if (PedidoDe(evento) is { } pedido) a.SetTag("musa.pedido_id", pedido);
        return a;
    }

    public static int? PedidoDe(object evento) => evento switch
    {
        PedidoCreado e => e.PedidoId,
        PedidoEnviado e => e.PedidoId,
        SubPedidoEnviado e => e.PedidoId,
        _ => null,
    };
}
