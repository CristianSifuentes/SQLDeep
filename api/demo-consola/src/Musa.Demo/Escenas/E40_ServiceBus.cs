namespace Musa.Demo.Escenas;

public sealed class E40_ServiceBus : IEscena
{
    public int Numero => 40;
    public string Titulo => "Un broker gestionado: Azure Service Bus, con el mismo contrato";
    public string Idea => "Un broker gestionado trae de serie lo que en RabbitMQ hubo que construir: cuenta entregas y tiene su subcola de muertos. El adaptador se achica y el contrato no cambia.";
    public string Analogia => "Mudarse de una casa propia a un edificio con portería: las cartas siguen llegando a tu nombre, pero ahora alguien más lleva la cuenta de las devueltas.";
    public (string, string) Entrevista => (
        "¿RabbitMQ o un broker gestionado en la nube? ¿Y cómo lo pruebas sin pagar ni depender de internet?",
        "Gestionado si no quiero operar el broker: el proveedor cuenta entregas, guarda los muertos y escala. El adaptador queda detrás "
        + "de la misma interfaz, y lo pruebo con el emulador oficial en Docker y el MISMO contrato que pasa en memoria y en RabbitMQ. "
        + "La cadena de conexión real va en user-secrets o en una variable de entorno, nunca en el repositorio.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Lo que cambia respecto de RabbitMQ (escena 30)");
        Ui.Info("Abanico          tópico «musa.hormonas» + una SUSCRIPCIÓN por receptor y tipo, filtrada por Subject = tipo");
        Ui.Ok("Reintentos       Service Bus cuenta las entregas (DeliveryCount): el adaptador ya no lleva «musa-entrega»");
        Ui.Ok("Muertos          subcola nativa por suscripción (MaxDeliveryCount = tope de la política); lo permanente va directo");
        Ui.Info("Contrato         el mismo cuerpo v1 (ContratoHormonas); MessageId = EventoId; musa-tipo y musa-version");

        Ui.Paso("Probado contra el emulador oficial (IntegracionTests/ContratoServiceBus)");
        Ui.Ok("mcr.microsoft.com/azure-messaging/servicebus-emulator + su SQL Server, en una red propia (Testcontainers)");
        Ui.Ok("El mismo ContratoDelBus: sobre, abanico, duplicado, pasajero, venenoso y permanente → 6 de 6");
        Ui.Ok("Todo el demo con MUSA_SERVICEBUS: las mismas 89 hormonas que en memoria");

        Ui.Paso("Para verlo en vivo (emulador)");
        Ui.Info("Levanta el emulador (ver README) y:");
        Ui.Info("MUSA_SERVICEBUS=\"Endpoint=sb://localhost;…;UseDevelopmentEmulator=true;\" MUSA_SERVICEBUS_ADMIN=\"Endpoint=sb://localhost:5300;…\" dotnet run --project src/Musa.Demo -- --todas");

        Ui.Paso("Contra Azure real (lo corres tú: la cuenta es tuya)");
        Ui.Info("1. Crea un namespace de Service Bus (nivel Standard: los tópicos no existen en Basic).");
        Ui.Info("2. dotnet user-secrets set MUSA_SERVICEBUS \"<cadena del namespace>\" --project src/Musa.Demo");
        Ui.Info("3. dotnet run --project src/Musa.Demo -- --todas");
        Ui.Nota("La cadena queda en ~/.microsoft/usersecrets/musa-demo, fuera del repositorio. Una variable de entorno con el mismo nombre la reemplaza.");

        Ui.Paso("Lo que el emulador no es");
        Ui.Mal("No persiste entre reinicios, admite 10 conexiones y 50 entidades, y en un Mac arm64 corre emulado (imagen amd64).");
        Ui.Info("Sirve para probar el adaptador y el contrato; el rendimiento y los límites reales se miden en Azure.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Musa.Plataforma.ServiceBus (BusServiceBus), ServiceBusEmulador, ContratoServiceBus, esta escena");
        Ui.Info("Ajustado:   Program.cs lee MUSA_SERVICEBUS de user-secrets o del entorno; el proyecto del demo tiene UserSecretsId");
        Ui.Ok("Sin tocar:  IBusDeEventos, el contrato, los receptores, la bandeja de salida y las escenas 1–39");
        return Task.CompletedTask;
    }
}
