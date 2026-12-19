namespace Musa.Demo.Escenas;

public sealed class E32_ProcesoAparte : IEscena
{
    public int Numero => 32;
    public string Titulo => "Un receptor en otro proceso: la misma célula, otra casa";
    public string Idea => "Notificaciones sale del demo y vive en su propio proceso. No cambió la clase: cambió dónde vive. Lo que comparten los dos procesos es el broker, nada más.";
    public string Analogia => "Mitosis: la célula hija lleva el mismo ADN y responde a las mismas hormonas, pero ya tiene su propia membrana. Si una enferma, la otra sigue.";
    public (string, string) Entrevista => (
        "¿Cuándo sacas un módulo de tu monolito a un servicio aparte, y qué se rompe?",
        "Cuando lo justifica algo concreto: escalarlo por separado, otro equipo, otra cadencia de despliegue o aislar sus fallas. "
        + "Si ya habla solo por eventos, mudarlo es cambiar dónde corre, no qué hace. Lo que se rompe son los supuestos de memoria "
        + "compartida: la bandeja de entrada de cada proceso ya no ve los duplicados del otro (va a una tabla compartida), y el "
        + "relevo de la bandeja de salida tiene que correr solo, no depender de que alguien cree un pedido.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Lo que hizo falta (casi nada, porque ya hablaba por hormonas)");
        Ui.Ok("src/Musa.Notificaciones: un host de .NET (Generic Host) con UN BackgroundService que suscribe la célula de siempre");
        Ui.Ok("Mismo nombre de receptor → misma cola «musa.Notificaciones.PedidoCreado»: el broker no sabe ni le importa en qué proceso está");
        Ui.Ok("MUSA_RECEPTORES_REMOTOS=Notificaciones → el demo deja de suscribirla; el resto sigue igual");
        Ui.Ok("RelevoBandejaDeSalida: cada 5 s despacha lo pendiente (PeriodicTimer), sin depender de que se cree un pedido");

        Ui.Paso("Probado con dos procesos de verdad (ProcesoRemotoTests)");
        Ui.Info("RabbitMQ en un contenedor → la prueba lanza «dotnet Musa.Notificaciones.dll» con MUSA_BUS → publica PedidoCreado #951 dos veces");
        Ui.Ok("El otro proceso (otro pid) avisa por email y WhatsApp una vez, e ignora el duplicado con su bandeja de entrada");

        Ui.Paso("Lo que deja de ser cierto al separar procesos");
        Ui.Mal("La bandeja de entrada vive en la memoria de cada proceso: con DOS instancias de Notificaciones compitiendo por la cola,");
        Ui.Mal("un duplicado que llegue a la otra instancia no se detecta.");
        Ui.Info("→ Para escalar: BandejaDeEntrada (Receptor, EventoId) PRIMARY KEY en una base compartida, insertada con el efecto (escena 20).");
        Ui.Mal("Notificaciones referencia el proyecto entero del demo para reusar la clase.");
        Ui.Info("→ Lo que de verdad debe compartirse son los CONTRATOS de las hormonas (DC25), no el código: es el siguiente paso.");

        Ui.Paso("Para verlo en vivo");
        Ui.Info("docker run -d --rm --name musa-rabbit -p 5672:5672 rabbitmq:4-management");
        Ui.Info("Terminal 1:  MUSA_BUS=amqp://guest:guest@localhost:5672 dotnet run --project src/Musa.Notificaciones");
        Ui.Info("Terminal 2:  MUSA_BUS=amqp://guest:guest@localhost:5672 MUSA_RECEPTORES_REMOTOS=Notificaciones dotnet run --project src/Musa.Demo -- --escena 8");
        Ui.Nota("Los avisos de la escena 8 aparecen en la Terminal 1. Apaga la Terminal 1, corre la escena otra vez y vuelve a encenderla: los avisos llegan igual, tarde.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   el proyecto Musa.Notificaciones (host + ReceptorRemoto), RelevoBandejaDeSalida, ProcesoRemotoTests, esta escena");
        Ui.Info("Ajustado:   Program.cs (MUSA_RECEPTORES_REMOTOS y el relevo cuando hay broker)");
        Ui.Ok("Sin tocar:  la célula Notificaciones, los notificadores, el bus, las hormonas y las escenas 1–31");
        return Task.CompletedTask;
    }
}
