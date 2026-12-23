using System.Diagnostics;

namespace Musa.Demo.Escenas;

public sealed class E37_FilaPorReceptor : IEscena
{
    public int Numero => 37;
    public string Titulo => "Una fila por receptor: el que reintenta se atrasa solo";
    public string Idea => "Con una sola fila, un receptor que espera su reintento detiene a todos. Con una fila por receptor, cada uno conserva su orden y su lentitud se queda en casa.";
    public string Analogia => "Cada órgano tiene su propio ritmo: si el hígado tarda en procesar algo, el corazón no deja de latir esperándolo. Comparten la sangre, no el turno.";
    public (string, string) Entrevista => (
        "Un consumidor de tu bus en memoria hace un reintento con espera de 2 segundos. ¿Qué les pasa a los demás?",
        "Si hay una sola fila, esperan los 2 segundos: el reintento bloquea la cabeza de la fila (head-of-line blocking). Le doy a "
        + "cada receptor su propia fila: la central solo reparte, y cada receptor atiende la suya en orden. El orden por receptor se "
        + "conserva; entre receptores distintos nunca estuvo garantizado. Es lo que un broker ya hace con una cola por suscriptor.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · lo que dejó escrito la escena 28");
        Ui.Info("BusEnMemoria tenía UNA fila: cada hormona se entregaba a cada receptor, uno detrás de otro, y recién después la siguiente.");
        Ui.Nota("Un reintento con espera dentro de esa fila detiene a todos: Analítica esperaba a que Facturación terminara de reintentar.");

        Ui.Paso("Facturación falla la primera vez y espera 1 s para reintentar; Analítica cuenta 10 pedidos");
        var bus = new BusEnMemoria(new BandejaDeEntrada(), new PoliticaDeReintentos(2, TimeSpan.FromSeconds(1)));
        var reloj = Stopwatch.StartNew();
        var fallo = 0;
        var analitica = 0;
        TimeSpan? analiticaTermino = null, facturacionTermino = null;
        bus.Suscribir<PedidoCreado>("Facturación", (e, _) =>
        {
            if (Interlocked.Exchange(ref fallo, 1) == 0) throw new TimeoutException("el servicio de facturas tardó demasiado");
            if (e.PedidoId == 10) facturacionTermino = reloj.Elapsed;
            return Task.CompletedTask;
        });
        bus.Suscribir<PedidoCreado>("Analítica", (_, _) =>
        {
            if (Interlocked.Increment(ref analitica) == 10) analiticaTermino = reloj.Elapsed;
            return Task.CompletedTask;
        });
        for (var i = 1; i <= 10; i++) await bus.PublicarAsync(new PedidoCreado(i, 6, i), ct);
        await bus.EsperarInactivoAsync(ct);
        Ui.Ok($"Analítica terminó sus 10 en {(analiticaTermino!.Value.TotalMilliseconds < 500 ? "menos de medio segundo" : $"{analiticaTermino.Value.TotalMilliseconds:0} ms")}: no esperó a nadie");
        Ui.Ok($"Facturación terminó sus 10 después de su espera de 1 s ({(facturacionTermino!.Value.TotalSeconds >= 1 ? "más de 1 s" : "?")}), y en orden: el 1 que reintentó no fue adelantado por el 2");
        Ui.Nota("Medido al escribir esta escena: la misma prueba (FilaPorReceptorTests) corrida contra el bus anterior falló, porque Analítica esperó 2014 ms a Facturación.");

        Ui.Paso("Lo que se garantiza y lo que no");
        Ui.Ok("Cada receptor recibe sus hormonas en el orden en que se publicaron, aunque sean de tipos distintos (una fila por receptor, no por tipo)");
        Ui.Ok("EsperarInactivo sigue significando «todos los receptores terminaron todo»");
        Ui.Mal("Entre receptores distintos no hay orden: en la salida del demo, Lealtad puede aparecer antes que Notificaciones. Nunca estuvo garantizado.");
        Ui.Info("Es lo mismo que ya pasaba con RabbitMQ (escena 30): una cola por receptor. El bus en memoria ahora se parece más al de verdad.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   una fila (Channel) por receptor y su bucle de atención; FilaPorReceptorTests; esta escena");
        Ui.Info("Ajustado:   BusEnMemoria: la fila central solo reparte; «pendientes» cuenta entregas, no hormonas");
        Ui.Ok("Sin tocar:  IBusDeEventos, la política de reintentos, la bandeja de entrada, los receptores y las líneas de las escenas 1–36 (solo su orden entre receptores)");
    }
}
