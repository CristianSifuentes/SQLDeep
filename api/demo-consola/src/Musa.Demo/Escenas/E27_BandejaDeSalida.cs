using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E27_BandejaDeSalida(ILectorCatalogo catalogo, ILectorVariantes variantes, CalculadoraDescuentos descuentos,
                                        ILectorGeografia geografia) : IEscena
{
    public int Numero => 27;
    public string Titulo => "Bandeja de salida: ninguna hormona se pierde entre guardar y publicar (DC23)";
    public string Idea => "Guardar y publicar son dos escrituras. La bandeja de salida las vuelve una: la hormona se guarda con el pedido y un relevo la publica después, hasta que salga.";
    public string Analogia => "Una vesícula: la célula empaqueta la hormona en el mismo instante en que la fabrica. Si la membrana todavía no la suelta, la vesícula espera; la señal no se evapora.";
    public (string, string) Entrevista => (
        "Guardas un pedido y publicas un evento. ¿Qué pasa si el broker está caído o el proceso muere entre las dos líneas?",
        "Que el pedido existe y nadie se entera: es una doble escritura. Uso una bandeja de salida: el evento se inserta en una "
        + "tabla en la MISMA transacción que el pedido y un relevo lo publica después, en orden, con reintentos. Eso da «al menos "
        + "una vez»: si la confirmación se pierde, lo republica con el mismo id, y la bandeja de entrada del receptor lo ignora. "
        + "Lo que falla N veces va a mensajes muertos para que lo vea una persona.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var broker = new BrokerSimulado(new BusEnMemoria(new BandejaDeEntrada()));
        var avisos = 0;
        broker.Suscribir<PedidoCreado>("Notificaciones", (e, _) =>
        {
            Interlocked.Increment(ref avisos);
            Ui.Hormona($"Notificaciones ← PedidoCreado #{e.PedidoId} ({e.EventoId.ToString()[..8]})");
            return Task.CompletedTask;
        });

        Ui.Paso("Auditoría · dos escrituras seguidas");
        Ui.Info("ServicioPedidos hacía:  await repositorio.GuardarAsync(pedido);  await bus.PublicarAsync(new PedidoCreado(…));");
        Ui.Nota("En memoria, y con el bus en el mismo proceso, nunca falló. Con un broker de verdad, entre esas dos líneas cabe una caída.");

        Ui.Paso("✗ Antes: guardar y luego publicar, con el broker caído");
        var repoViejo = new PedidosEnMemoria();
        var huerfano = Pedido.EnLinea(927, 8, DateTime.Now);
        huerfano.AgregarLinea((await variantes.VariantesAsync(ct)).First(v => v.VarianteId == 22), 1);
        await repoViejo.GuardarAsync(huerfano, ct: ct);
        broker.FallarProximas = 1;
        try { await broker.PublicarAsync(new PedidoCreado(huerfano.PedidoId, 8, huerfano.Total), ct); }
        catch (InvalidOperationException ex) { Ui.Mal($"Publicar → {ex.Message}"); }
        Ui.Mal($"El pedido #{huerfano.PedidoId} existe ({repoViejo.Obtener(927) is not null}), el cliente no recibió aviso y la hormona no está en ninguna parte");

        Ui.Paso("✓ Ahora: el pedido y su hormona se guardan juntos");
        var repo = new PedidosEnMemoria();
        var servicio = new ServicioPedidos(catalogo, variantes, repo, descuentos, broker, geografia, TimeProvider.System);
        broker.FallarProximas = 1;
        var pedido = (await servicio.CrearAsync(new SolicitudPedido(8, null, null, [(22, 1)]), ct)).Valor!;
        Ui.Ok($"CrearAsync → pedido #{pedido.PedidoId} creado · en la bandeja de salida: {Describir(repo.BandejaDeSalida.Pendientes)}");
        Ui.Info($"Avisos enviados: {avisos}. El broker sigue caído; nada se perdió.");
        Ui.Info("… el broker vuelve. La próxima vuelta del relevo:");
        Ui.Ok($"{await repo.BandejaDeSalida.DespacharAsync(broker, ct)} hormona publicada");
        await broker.EsperarInactivoAsync(ct);

        Ui.Paso("La confirmación se pierde: al menos una vez");
        broker.PublicarSinConfirmar = true;
        var otro = (await servicio.CrearAsync(new SolicitudPedido(8, null, null, [(33, 1)]), ct)).Valor!;
        await broker.EsperarInactivoAsync(ct);
        Ui.Info($"Pedido #{otro.PedidoId}: el broker lo recibió, pero sin confirmación la hormona sigue en la bandeja ({repo.BandejaDeSalida.Pendientes.Count})");
        await repo.BandejaDeSalida.DespacharAsync(broker, ct);
        await broker.EsperarInactivoAsync(ct);
        Ui.Ok($"Se republicó con el MISMO EventoId y la bandeja de entrada de Notificaciones la ignoró: {avisos} avisos por 2 pedidos");

        Ui.Paso("Lo que nunca sale: mensajes muertos (R19 del lado de salida)");
        broker.FallarProximas = BandejaDeSalida.MaxIntentos;
        await servicio.CrearAsync(new SolicitudPedido(8, null, null, [(1, 1)]), ct);
        for (var i = 1; i < BandejaDeSalida.MaxIntentos; i++) await repo.BandejaDeSalida.DespacharAsync(broker, ct);
        foreach (var (h, motivo) in repo.BandejaDeSalida.MensajesMuertos)
            Ui.Mal($"{h.GetType().Name} {h.EventoId.ToString()[..8]} → mensajes muertos: {motivo}");
        Ui.Nota("No se reintenta para siempre ni se borra: una persona decide si la republica o la descarta.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   BandejaDeSalida (orden de llegada, reintentos, mensajes muertos), BrokerSimulado, esta escena");
        Ui.Info("Ajustado:   IRepositorioPedidos.GuardarAsync recibe las hormonas (opcional) y expone su bandeja; ServicioPedidos guarda y luego despacha");
        Ui.Ok("Sin tocar:  el bus, los receptores, las hormonas y lo que enseña la escena 4 (los métodos del repositorio y el constructor del servicio)");

        Ui.Paso("En SQL, con un broker de verdad");
        Ui.Info("1. BandejaDeSalida (Secuencia IDENTITY, EventoId UNIQUE, Tipo, Contenido JSON, OcurrioEn, PublicadoEn NULL, Intentos)");
        Ui.Info("2. INSERT Pedidos + INSERT BandejaDeSalida en la MISMA transacción (misma conexión): o entran los dos o ninguno");
        Ui.Info("3. Relevo (BackgroundService con PeriodicTimer): SELECT … WHERE PublicadoEn IS NULL ORDER BY Secuencia → publicar → UPDATE PublicadoEn");
        Ui.Nota("Alternativa sin relevo propio: leer la tabla con CDC (Debezium). Falta: mensajes muertos del lado de los RECEPTORES (R19).");
    }

    private static string Describir(IReadOnlyList<IHormona> hormonas) =>
        hormonas.Count == 0 ? "vacía" : string.Join(", ", hormonas.Select(h => $"{h.GetType().Name} {h.EventoId.ToString()[..8]}"));
}
