using Musa.Demo.Mensajeria;

namespace Musa.Demo.Escenas;

public sealed class E28_MensajesMuertos(Notificaciones notificaciones) : IEscena
{
    public int Numero => 28;
    public string Titulo => "Mensajes muertos: un receptor que falla siempre no se pierde en silencio (R19)";
    public string Idea => "Lo pasajero se reintenta solo; lo que nunca va a funcionar se aparta, por receptor, para que lo vea una persona. Ni se pierde ni se reintenta para siempre.";
    public string Analogia => "El sistema inmune: una infección leve se resuelve sola; un patógeno que no se puede destruir se encapsula en un granuloma. Queda aislado y a la vista, y el resto del organismo sigue funcionando.";
    public (string, string) Entrevista => (
        "Un consumidor de tu cola falla siempre con un mensaje. ¿Qué haces?",
        "Distingo lo pasajero de lo venenoso. Reintento unas pocas veces con espera creciente; si no sale, lo muevo a una cola de "
        + "mensajes muertos por consumidor (los demás ya lo procesaron), con el motivo y el mensaje entero. Alerto, una persona "
        + "arregla la causa y lo reenvía solo a ese consumidor; la idempotencia evita un segundo efecto. Nunca lo reintento para "
        + "siempre: bloquea la fila y gasta recursos.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(20)));
        var analitica = 0;
        var facturacionCaida = false;
        var facturas = 0;
        var lenta = 0;
        bus.Suscribir<PedidoCreado>("Notificaciones", notificaciones.AlCrearseUnPedido);
        bus.Suscribir<PedidoCreado>("Analítica", (_, _) => { Interlocked.Increment(ref analitica); return Task.CompletedTask; });
        bus.Suscribir<PedidoCreado>("Facturación", (e, _) => // EJEMPLO: un servicio externo de facturas
        {
            if (e.PedidoId == 941 && ++lenta < 3) throw new TimeoutException("el servicio de facturas tardó demasiado");
            if (facturacionCaida) throw new InvalidOperationException("servicio de facturas caído");
            Interlocked.Increment(ref facturas);
            return Task.CompletedTask;
        });

        Ui.Paso("Auditoría · hasta hoy, una falla se escribía en consola y se olvidaba");
        Ui.Info("BusEnMemoria: catch → Ui.Mal(\"… falló con …\") y sigue. La escena 20 la reintentaba solo si alguien REENVIABA el evento.");
        Ui.Nota("Nadie lo reenvía solo. Con un receptor que falla siempre, esa hormona se perdía para él sin que nadie lo supiera.");

        Ui.Paso("1 · Lo pasajero: se reintenta solo, con espera creciente");
        await bus.PublicarAsync(new PedidoCreado(941, 8, 120m), ct);
        await bus.EsperarInactivoAsync(ct);
        Ui.Ok($"Facturación lo logró al tercer intento · mensajes muertos: {bus.MensajesMuertos.Count}");

        Ui.Paso("2 · Lo venenoso: un PedidoCreado de un cliente que no existe");
        await bus.PublicarAsync(new PedidoCreado(942, 999, 50m), ct);
        await bus.PublicarAsync(new PedidoCreado(943, 8, 75m), ct);
        await bus.EsperarInactivoAsync(ct);
        Ui.Ok($"Analítica procesó los 3 ({analitica}), Facturación también ({facturas}): un receptor enfermo no contagia a los demás");
        Ui.Nota("El error no es de red: Notificaciones busca al cliente con First() y el 999 no está. Reintentarlo mil veces no lo arregla.");

        Ui.Paso("3 · Facturación se cae un rato");
        facturacionCaida = true;
        await bus.PublicarAsync(new PedidoCreado(944, 8, 90m), ct);
        await bus.EsperarInactivoAsync(ct);

        Ui.Paso("La cola de mensajes muertos, por receptor");
        foreach (var m in bus.MensajesMuertos)
            Ui.Mal($"{m.Receptor,-15} {m.Evento.GetType().Name} #{((PedidoCreado)m.Evento).PedidoId} · {m.Intentos} intentos · {m.Motivo}");

        Ui.Paso("Una persona decide, caso por caso");
        facturacionCaida = false;
        var factura = bus.MensajesMuertos.First(m => m.Receptor == "Facturación");
        Ui.Ok($"Facturación volvió → reintentar #944: {(await bus.ReintentarAsync(factura, ct) ? "procesado" : "no")} · facturas: {facturas}");
        Ui.Info($"Reintentarlo otra vez → {(await bus.ReintentarAsync(factura, ct) ? "procesado" : "ya no está en la cola: no hay segunda factura")}");
        Ui.Info($"El de Notificaciones (#942) queda para quien sepa si el cliente 999 debe existir: {bus.MensajesMuertos.Count} en la cola");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   PoliticaDeReintentos, MensajeMuerto, BusEnMemoria.MensajesMuertos y ReintentarAsync, esta escena");
        Ui.Info("Ajustado:   BusEnMemoria (reintenta según la política; un parámetro opcional al final) y 1 línea en Program.cs (3 intentos)");
        Ui.Ok("Sin tocar:  IBusDeEventos, los receptores, las hormonas y la escena 20 (su bus usa un intento: el caso de siempre)");

        Ui.Paso("Con un broker de verdad");
        Ui.Info("Azure Service Bus: subcola de mensajes muertos por suscripción (MaxDeliveryCount). RabbitMQ: dead-letter exchange.");
        Ui.Info("En SQL, del lado del receptor: MensajesMuertos (Receptor, EventoId, Contenido JSON, Intentos, Motivo, Momento) y una alerta.");
        Ui.Nota("Aquí los reintentos detienen la fila mientras esperan; en un broker cada mensaje se reintenta por separado. Pendiente: no reintentar lo que se sabe permanente.");
    }
}
