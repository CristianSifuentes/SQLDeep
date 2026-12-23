using Musa.Demo.Mensajeria;

namespace Musa.Demo.Escenas;

public sealed class E34_FallasPermanentes(Notificaciones notificaciones) : IEscena
{
    public int Numero => 34;
    public string Titulo => "Lo permanente no se reintenta: el receptor dice qué pasó, la política decide";
    public string Idea => "Reintentar sirve para lo pasajero. Un cliente que no existe no va a aparecer al tercer intento: se declara permanente y va directo a mensajes muertos.";
    public string Analogia => "El sistema inmune distingue una herida que sana sola de un cuerpo extraño que no se va a disolver: a la primera le da tiempo, al segundo lo encapsula de inmediato.";
    public (string, string) Entrevista => (
        "¿Todos los errores de un consumidor se reintentan?",
        "No. Separo pasajeros (timeout, servicio caído) de permanentes (dato inválido, entidad que no existe). El código que conoce el "
        + "dominio dice cuál es, con un tipo de excepción propio; la política de reintentos decide qué hace con él. Lo permanente va "
        + "directo a mensajes muertos: no gasta reintentos, no retrasa la fila y llega antes a una persona.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · lo que dejó escrito la escena 28");
        Ui.Info("Notificaciones buscaba al cliente con First(): si no existía, «Sequence contains no matching element» (un error del runtime, en inglés).");
        Ui.Info("La política reintentaba 3 veces con espera creciente algo que nunca iba a funcionar.");

        Ui.Paso("1 · El receptor dice QUÉ pasó, con nombre");
        Ui.Ok("Notificaciones: FirstOrDefault(...) ?? throw new FallaPermanente(\"el cliente 999 no existe\")");
        Ui.Nota("El receptor no decide si se reintenta: solo dice que reintentar no cambiaría nada.");

        Ui.Paso("2 · La política decide qué hacer con eso");
        foreach (var (nombre, politica) in new[]
                 {
                     ("Sin criterio (escena 28)", new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(20))),
                     ("Con criterio (Program.cs)", new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(20), PoliticaDeReintentos.FallaDeclaradaPermanente)),
                 })
        {
            Ui.Info($"{nombre}:");
            var bus = new BusEnMemoria(new BandejaDeEntrada(), politica);
            var intentos = 0;
            var lento = 0;
            bus.Suscribir<PedidoCreado>("Notificaciones", async (e, c) => { intentos++; await notificaciones.AlCrearseUnPedido(e, c); });
            bus.Suscribir<PedidoCreado>("Facturación", (_, _) => ++lento < 3 ? throw new TimeoutException("el servicio de facturas tardó demasiado") : Task.CompletedTask);
            await bus.PublicarAsync(new PedidoCreado(951, 999, 50m), ct);
            await bus.EsperarInactivoAsync(ct);
            Ui.Ok($"   Notificaciones: {intentos} intento(s) para el cliente 999 · Facturación: {lento} intentos para el timeout · muertos: {bus.MensajesMuertos.Count}");
        }
        Ui.Nota("Con criterio, lo permanente no gastó reintentos ni retrasó la fila; el timeout se siguió reintentando igual.");

        Ui.Paso("3 · Lo mismo en RabbitMQ");
        Ui.Info("BusRabbitMq usa la misma regla: una FallaPermanente se rechaza sin reencolar en el primer intento → musa.muertos.");
        Ui.Ok("El contrato del bus tiene una prueba más («lo permanente muere al primer intento») y pasa contra los dos transportes.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   FallaPermanente, PoliticaDeReintentos.EsPermanente (opcional, al final) y Reintenta, esta escena");
        Ui.Info("Ajustado:   Notificaciones lanza FallaPermanente; los dos buses preguntan a la política; Program.cs y Musa.Notificaciones activan el criterio");
        Ui.Ok("Sin tocar:  IBusDeEventos, las hormonas, la bandeja de entrada y la política por defecto (sin criterio = como antes)");
        Ui.Nota("Lo único visible en escenas anteriores: la escena 28 ahora muestra «el cliente 999 no existe» en vez del mensaje del runtime.");
    }
}
