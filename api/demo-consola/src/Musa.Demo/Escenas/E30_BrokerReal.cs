using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E30_BrokerReal : IEscena
{
    public int Numero => 30;
    public string Titulo => "Un broker de verdad: el mismo contrato, otro transporte";
    public string Idea => "Cuando la idempotencia, la bandeja de salida y los mensajes muertos ya existen, un broker es solo un adaptador. Lo prueba el mismo contrato corrido contra los dos.";
    public string Analogia => "Pasar de la difusión dentro de una célula al torrente sanguíneo: la hormona y su receptor son los mismos; cambia el medio por el que viajan, y el medio tiene sus propias reglas (tarda, se duplica, se pierde).";
    public (string, string) Entrevista => (
        "¿Cómo introduces RabbitMQ (o Service Bus) en un sistema que hoy usa eventos en memoria?",
        "Al final, no al principio. Primero hago que el diseño tolere lo que trae un broker: identidad en cada evento, receptores "
        + "idempotentes, bandeja de salida y mensajes muertos. Después el broker es un adaptador detrás de la misma interfaz, y escribo "
        + "las pruebas del contrato UNA vez y las corro contra el bus en memoria y contra un RabbitMQ real en un contenedor "
        + "(Testcontainers). Si pasan las dos, el cambio es una línea en la raíz de composición.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Lo que ya estaba listo antes de tocar un broker (escalera DC24)");
        Ui.Ok("Escena 20 · EventoId + bandeja de entrada: un duplicado no produce un segundo efecto");
        Ui.Ok("Escena 27 · bandeja de salida: guardar y publicar ya no se separan");
        Ui.Ok("Escena 28 · reintentos y mensajes muertos por receptor");
        Ui.Nota("Por eso este paso es pequeño: el broker trae «al menos una vez», reentregas y caídas, y el diseño ya las esperaba.");

        Ui.Paso("Cómo se traduce cada decisión a RabbitMQ");
        Ui.Info("Sobre (DC21)            EventoId → MessageId · tipo → Type · cuerpo JSON · persistente");
        Ui.Info("Abanico                 exchange topic «musa.hormonas», routing key = tipo; una cola quorum por receptor y tipo");
        Ui.Info("Publicar                con confirmaciones del broker: si no confirma, lanza y la bandeja de salida reintenta");
        Ui.Info("Reintentos (DC33)       copia a la cola de ESE receptor con «musa-entrega» = n; los demás no la ven otra vez");
        Ui.Info("Mensajes muertos        al último intento, rechazo sin reencolar → dead-letter exchange «musa.muertos»");
        Ui.Info("Idempotencia (DC22)     sigue en el receptor: el broker no garantiza «exactamente una vez»");

        Ui.Paso("El contrato, escrito una vez y corrido dos veces (tests/Musa.Demo.IntegracionTests)");
        Ui.Info("ContratoDelBus: el sobre llega entero · cada receptor recibe su copia · un duplicado no produce efecto ·");
        Ui.Info("                lo pasajero se reintenta y no muere · lo venenoso muere solo para su receptor");
        Ui.Ok("ContratoEnMemoria  5/5 · sin Docker, siempre");
        Ui.Ok("ContratoRabbitMq   5/5 · RabbitMQ 4 real en un contenedor (Testcontainers); se salta si no hay Docker");

        var amqp = Environment.GetEnvironmentVariable("MUSA_BUS");
        Ui.Paso(string.IsNullOrWhiteSpace(amqp) ? "En vivo (opcional)" : "En vivo, contra el broker de MUSA_BUS");
        if (string.IsNullOrWhiteSpace(amqp))
        {
            Ui.Info("Sin MUSA_BUS esta escena no se conecta a nada. Para verlo en vivo:");
            Ui.Info("   docker run -d --rm --name musa-rabbit -p 5672:5672 rabbitmq:4-management");
            Ui.Info("   MUSA_BUS=amqp://guest:guest@localhost:5672 dotnet run --project src/Musa.Demo -- --todas");
            Ui.Nota("Con MUSA_BUS, TODO el demo (escenas 1–30) usa RabbitMQ: es la misma línea de Program.cs.");
        }
        else
            await EnVivoAsync(new Uri(amqp), ct);

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   BusRabbitMq (Salida), el proyecto Musa.Demo.IntegracionTests con el contrato, esta escena");
        Ui.Info("Ajustado:   Program.cs elige el transporte con MUSA_BUS; RabbitMQ.Client 7.3.1");
        Ui.Ok("Sin tocar:  IBusDeEventos, las hormonas, los receptores, ServicioPedidos, la bandeja de salida y las escenas 1–29");
        Ui.Nota("Deuda escrita: Suscribir es síncrono (nació en memoria) y espera la E/S al arrancar; las tuplas viajan como Item1/Item2 (DC25: contrato explícito).");
    }

    private static async Task EnVivoAsync(Uri amqp, CancellationToken ct)
    {
        await using var bus = await BusRabbitMq.ConectarAsync(amqp, new BandejaDeEntrada(), new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(50)),
                                                              prefijo: $"escena30-{Guid.NewGuid():N}"[..20], ct: ct);
        var avisos = 0;
        bus.Suscribir<PedidoCreado>("Notificaciones", (e, _) =>
        {
            if (e.ClienteId == 999) throw new InvalidOperationException("el cliente 999 no existe");
            Interlocked.Increment(ref avisos);
            Ui.Hormona($"Notificaciones ← PedidoCreado #{e.PedidoId} por RabbitMQ ({e.EventoId.ToString()[..8]})");
            return Task.CompletedTask;
        });
        var evento = new PedidoCreado(951, 8, 120m);
        await bus.PublicarAsync(evento, ct);
        await bus.PublicarAsync(evento, ct); // el mismo, otra vez
        await bus.PublicarAsync(new PedidoCreado(952, 999, 10m), ct);
        await bus.EsperarInactivoAsync(ct);
        await Task.Delay(300, ct); // el dead-lettering ocurre en el broker
        Ui.Ok($"{avisos} aviso por 2 entregas del mismo evento · {await bus.MuertosEnColaAsync(ct)} en {bus.ColaDeMuertos}");
    }
}
