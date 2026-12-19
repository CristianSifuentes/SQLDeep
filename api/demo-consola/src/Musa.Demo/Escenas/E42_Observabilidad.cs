using System.Collections.Concurrent;
using System.Diagnostics;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E42_Observabilidad(ILectorCatalogo catalogo, ILectorVariantes variantes, CalculadoraDescuentos descuentos,
                                       ILectorGeografia geografia) : IEscena
{
    public int Numero => 42;
    public string Titulo => "Observabilidad: seguir un pedido de punta a punta";
    public string Idea => "Cuando un pedido cruza bandejas, brokers y procesos, un log por pieza ya no alcanza. Una traza lo sigue entero: cada paso sabe de qué paso viene.";
    public string Analogia => "Un marcador radiactivo en una molécula: se inyecta una vez y se ve por cada órgano que pasa, aunque cambie de vaso sanguíneo.";
    public (string, string) Entrevista => (
        "Un cliente dice que nunca le llegó el aviso de su pedido. Tu sistema tiene un outbox, un broker y un servicio aparte. ¿Cómo lo investigas?",
        "Con trazas distribuidas: el contexto W3C (traceparent) viaja en los encabezados de cada mensaje, y cada paso abre un tramo hijo "
        + "del anterior. Lo delicado es el outbox: el contexto se guarda junto con el mensaje, para que el relevo que publica minutos "
        + "después siga en la traza del pedido. Con el id de traza veo dónde se cortó: si se publicó, si el receptor falló, cuántos "
        + "reintentos hubo, y si terminó en mensajes muertos.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var tramos = new ConcurrentQueue<Activity>();
        using var oyente = new ActivityListener // en producción: el exportador de OpenTelemetry hacia un colector
        {
            ShouldListenTo = f => f.Name == Trazas.Nombre,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = tramos.Enqueue,
        };
        ActivitySource.AddActivityListener(oyente);

        Ui.Paso("Auditoría · R20, el sobre a medias");
        Ui.Info("Cada hormona tenía identidad (EventoId, escena 20), pero no hora ni rastro: no se podía ordenar ni seguir entre procesos.");
        Ui.Nota("La bandeja de salida (27), el broker (30), el proceso aparte (32) y los reintentos (28) multiplicaron los lugares donde algo se puede perder.");

        Ui.Paso("Lo que se agregó");
        Ui.Ok("OcurrioEn en cada hormona (opcional y al final; en el cable, «ocurrioEn»): la referencia del contrato se regrabó a propósito");
        Ui.Ok("Trazas: System.Diagnostics.Activity (la base de OpenTelemetry) con nombres messaging.* y el traceparent W3C en los encabezados");
        Ui.Ok("La bandeja de salida guarda el contexto con cada hormona: el relevo publica después y sigue en la traza del pedido");

        Ui.Paso("Un pedido con el broker caído, seguido de punta a punta");
        var broker = new BrokerSimulado(new BusEnMemoria(new BandejaDeEntrada(), new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(10)))) { FallarProximas = 1 };
        var lento = 0;
        broker.Suscribir<PedidoCreado>("Notificaciones", (_, _) => Task.CompletedTask);
        broker.Suscribir<PedidoCreado>("Facturación", (_, _) => ++lento < 2 ? throw new TimeoutException("el servicio de facturas tardó demasiado") : Task.CompletedTask);
        var repo = new PedidosEnMemoria();
        var servicio = new ServicioPedidos(catalogo, variantes, repo, descuentos, broker, geografia, TimeProvider.System);
        var pedido = (await servicio.CrearAsync(new SolicitudPedido(8, null, null, [(22, 1)]), ct)).Valor!;
        Ui.Info($"Pedido #{pedido.PedidoId} creado; el broker no estaba: la hormona espera en la bandeja de salida.");
        await Task.Run(() => repo.BandejaDeSalida.DespacharAsync(broker, ct), ct); // el relevo, más tarde, en otra tarea
        await broker.EsperarInactivoAsync(ct);

        var raiz = tramos.First(a => a.DisplayName == "crear pedido" && Equals(a.GetTagItem("musa.pedido_id"), pedido.PedidoId));
        var traza = tramos.Where(a => a.TraceId == raiz.TraceId).ToList();
        Ui.Info($"Traza {raiz.TraceId} · {traza.Count} tramos:");
        Dibujar(raiz, traza, 1);
        Ui.Nota("El relevo corrió en otra tarea y sin traza ambiente, y aun así todo cuelga del mismo «crear pedido».");

        Ui.Paso("Entre procesos y brokers (IntegracionTests/TrazasEntreProcesosTests)");
        Ui.Ok("RabbitMQ: el tramo del receptor es hijo del que publicó (traceparent en los encabezados AMQP)");
        Ui.Ok("Azure Service Bus (emulador): lo mismo, en ApplicationProperties");
        Ui.Ok("Otro proceso: Musa.Notificaciones imprime «traza …» y es la misma que abrió la prueba");
        Ui.Mal("Pendiente: SQS (vive en su propia rama) todavía no propaga el traceparent; y aquí no hay exportador: falta OpenTelemetry → un colector.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Trazas (Plataforma), OcurrioEn y sus grabaciones v1-con-hora, ObservabilidadTests, TrazasEntreProcesosTests, esta escena");
        Ui.Info("Ajustado:   los buses, la bandeja de salida y ServicioPedidos abren tramos; Notificaciones escucha e imprime su traza");
        Ui.Ok("Sin tocar:  los receptores, las reglas de negocio y, sin nadie que escuche trazas, la salida de las escenas 1–41");
    }

    private static void Dibujar(Activity tramo, List<Activity> todos, int nivel)
    {
        var resultado = tramo.GetTagItem("musa.resultado") is { } r ? $" · {r}" : "";
        var fallos = tramo.Events.Count(e => e.Name == "intento fallido") is var n and > 0 ? $" · {n} intento(s) fallido(s)" : "";
        var error = tramo.Status == ActivityStatusCode.Error ? $" · ✗ {tramo.StatusDescription}" : "";
        Ui.Info($"{new string(' ', nivel * 3)}└ {tramo.DisplayName}  [{Tipo(tramo.Kind)}]{resultado}{fallos}{error}");
        foreach (var hijo in todos.Where(a => a.ParentSpanId == tramo.SpanId).OrderBy(a => a.StartTimeUtc))
            Dibujar(hijo, todos, nivel + 1);
    }

    private static string Tipo(ActivityKind k) => k switch
    {
        ActivityKind.Producer => "publica",
        ActivityKind.Consumer => "recibe",
        _ => "interno",
    };
}
