using Musa.Demo.Mensajeria;

namespace Musa.Demo.Escenas;

public sealed class E35_BandejaCompartida : IEscena
{
    public int Numero => 35;
    public string Titulo => "La bandeja de entrada compartida: dos instancias, un solo efecto";
    public string Idea => "Para escalar un receptor a varias instancias, la memoria de «qué ya procesé» no puede vivir en cada una. Va a una tabla, y la clave primaria es el árbitro.";
    public string Analogia => "Un tejido con muchas células del mismo tipo: si cada una llevara su propia cuenta, dos responderían a la misma señal. La matriz que comparten guarda la marca de «esto ya se atendió».";
    public (string, string) Entrevista => (
        "Escalas un consumidor a tres instancias. ¿Cómo evitas que un mensaje duplicado se procese dos veces?",
        "La idempotencia no puede vivir en memoria: cada instancia vería solo sus duplicados. Uso una tabla (Receptor, EventoId) con "
        + "clave primaria y el INSERT decide: el que choca con la clave es un duplicado. Si el efecto vive en la misma base, va en la "
        + "misma transacción que el INSERT; si es externo (un email), acepto que una caída entre los dos deja el evento como procesado "
        + "sin efecto, y lo digo.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("El problema que dejó escrito la escena 32");
        Ui.Info($"Una bandeja por instancia → el duplicado produce {await DosInstancias(new BandejaDeEntrada(), new BandejaDeEntrada(), ct)} efectos");
        var compartida = new BandejaDeEntrada();
        Ui.Ok($"La MISMA bandeja para las dos → {await DosInstancias(compartida, compartida, ct)} efecto");
        Ui.Nota("Dos buses en memoria hacen de dos procesos. Entre procesos de verdad, «la misma bandeja» tiene que ser una tabla.");

        Ui.Paso("BandejaDeEntradaSql: la clave primaria es el árbitro");
        Ui.Info("CREATE TABLE BandejaDeEntrada (Receptor NVARCHAR(100), EventoId UNIQUEIDENTIFIER, ProcesadoEn DATETIME2,");
        Ui.Info("                               PRIMARY KEY (Receptor, EventoId))");
        Ui.Info("PrimeraVez = INSERT … → entra: es la primera vez · choca con la clave (error 2627): es un duplicado");
        Ui.Info("Olvidar    = DELETE … → si el receptor falló, otra entrega lo puede reintentar");
        Ui.Nota("Mismo patrón que la reserva (escena 18) y el acuerdo (29): lo que se decide una sola vez, lo decide la base.");

        Ui.Paso("Probado con SQL Server y dos procesos de verdad (IntegracionTests/BandejaCompartidaTests)");
        Ui.Ok("Un SQL Server DE PRUEBA en su propio contenedor (Testcontainers), con una base «MusaMensajeria_…» por prueba: nunca la base de Musa");
        Ui.Ok("50 instancias a la vez con el mismo evento → 1 gana");
        Ui.Ok("Dos procesos Musa.Notificaciones compiten por la cola y comparten la tabla → copias del mismo evento repartidas entre los dos, 1 solo aviso");

        Ui.Paso("Para verlo en vivo");
        Ui.Info("MUSA_BANDEJA=\"Server=…;Database=MusaMensajeria;…\" MUSA_BUS=amqp://… dotnet run --project src/Musa.Notificaciones   (en dos terminales)");

        Ui.Paso("Lo que esto NO resuelve (escrito)");
        Ui.Mal("Un email no vive en la base: si el proceso muere entre el INSERT y el envío, el evento queda «procesado» sin aviso (como mucho una vez).");
        Ui.Info("→ Un efecto que SÍ vive en la base (bajar stock) va en la misma transacción que el INSERT: un solo efecto, garantizado.");
        Ui.Mal("Es lo primero que escribe en una base en todo el demo (DC2 decía «solo lectura»).");
        Ui.Info("→ Por eso tiene su propia conexión (MUSA_BANDEJA) y su propia tabla, en una base de mensajería: nunca toca las 9 tablas de Musa.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   IBandejaDeEntrada, BandejaDeEntradaSql, SqlServerReal y BandejaCompartidaTests, esta escena");
        Ui.Info("Ajustado:   los dos buses reciben IBandejaDeEntrada (la de memoria la implementa); Musa.Notificaciones usa MUSA_BANDEJA");
        Ui.Ok("Sin tocar:  BandejaDeEntrada (en memoria), la escena 20, los receptores y las escenas 1–34");
    }

    private static async Task<int> DosInstancias(BandejaDeEntrada a, BandejaDeEntrada b, CancellationToken ct)
    {
        var efectos = 0;
        var busA = new BusEnMemoria(a);
        var busB = new BusEnMemoria(b);
        busA.Suscribir<PedidoCreado>("Notificaciones", (_, _) => { Interlocked.Increment(ref efectos); return Task.CompletedTask; });
        busB.Suscribir<PedidoCreado>("Notificaciones", (_, _) => { Interlocked.Increment(ref efectos); return Task.CompletedTask; });
        var evento = new PedidoCreado(951, 8, 120m);
        await busA.PublicarAsync(evento, ct);
        await busB.PublicarAsync(evento, ct);
        await busA.EsperarInactivoAsync(ct);
        await busB.EsperarInactivoAsync(ct);
        return efectos;
    }
}
