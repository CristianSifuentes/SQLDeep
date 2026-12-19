using Musa.Demo.Datos;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E20_Idempotencia(ILectorCatalogo catalogo, ILectorVariantes variantes, ILectorGeografia geografia,
                                     IEnumerable<Dominio.IAgrupadorGeografico> agrupadores, BandejaDeEntrada bandeja) : IEscena
{
    public int Numero => 20;
    public string Titulo => "Receptores idempotentes: el mismo hecho dos veces, un solo efecto (R18)";
    public string Idea => "Fuera del proceso, los eventos llegan «al menos una vez». Cada receptor recuerda qué hechos ya procesó y no los repite.";
    public string Analogia => "Desensibilización: una célula que ya respondió a una hormona no reacciona igual al mismo estímulo repetido.";
    public (string, string) Entrevista => (
        "Tu broker entrega «al menos una vez». ¿Cómo evitas descontar el stock dos veces?",
        "Cada evento trae un id que nace con él; cada consumidor tiene una bandeja de entrada con los ids que ya procesó, guardada "
        + "en la misma transacción que su efecto. Deduplico por identidad, no por contenido: dos pedidos iguales son dos hechos. "
        + "Si el manejador falla, el id se olvida para poder reintentar. No confío en un «exactamente una vez» del broker.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("El problema: el mismo PedidoEnviado y el mismo PedidoCreado, entregados dos veces");
        var (stockSin, pedidosSin) = await Entregar(null, ct);
        Ui.Mal($"Sin bandeja:  stock de la acuarela 18 → {stockSin} (descontó 4, no 2) · Analítica cuenta {pedidosSin} pedidos, no 1");

        var propia = new BandejaDeEntrada();
        var (stockCon, pedidosCon) = await Entregar(propia, ct);
        Ui.Ok($"Con bandeja:  stock de la acuarela 18 → {stockCon} · Analítica cuenta {pedidosCon} pedido");
        Ui.Info($"La bandeja recuerda {propia.Procesados("Inventario")} hecho de Inventario y {propia.Procesados("Analítica")} de Analítica");
        Ui.Nota("Hoy, en proceso, no pasa: cada evento llega una vez. Con un broker sí pasa, y por eso se resuelve ANTES de conectarlo.");

        Ui.Paso("Identidad, no contenido");
        var a = new PedidoCreado(201, 6, 100m);
        var b = new PedidoCreado(201, 6, 100m);
        Ui.Info($"Dos eventos con el mismo contenido: {a.EventoId.ToString()[..8]} y {b.EventoId.ToString()[..8]} → dos hechos, los dos cuentan");
        Ui.Info($"El mismo evento reenviado conserva su id: {a.EventoId.ToString()[..8]} = {(a with { }).EventoId.ToString()[..8]} → un hecho");

        Ui.Paso("Un receptor que falla puede reintentar");
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Frágil", (_, _) =>
            ++intentos == 1 ? throw new InvalidOperationException("caída momentánea") : Task.CompletedTask);
        var evento = new PedidoCreado(202, 6, 50m);
        for (var i = 0; i < 3; i++) await bus.PublicarAsync(evento, ct);
        await bus.EsperarInactivoAsync(ct);
        Ui.Ok($"3 entregas del mismo evento → {intentos} intentos: falló, la bandeja lo olvidó, reintentó y luego ignoró el duplicado");

        Ui.Paso("El organismo ya está protegido");
        var total = bandeja.Procesados("Notificaciones") + bandeja.Procesados("Analítica") + bandeja.Procesados("Inventario");
        Ui.Info(total == 0
            ? "El bus del demo ya usa la bandeja compartida (corre --todas para verla con los pedidos de las escenas anteriores)"
            : $"El bus del demo usa la bandeja compartida: {bandeja.Procesados("Notificaciones")} avisos, {bandeja.Procesados("Analítica")} hechos de Analítica y {bandeja.Procesados("Inventario")} de Inventario, cada uno procesado una sola vez");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   IHormona, EventoId (nace solo, sin tocar constructores), BandejaDeEntrada, esta escena");
        Ui.Info("Ajustado:   BusEnMemoria consulta la bandeja antes de cada receptor; 2 líneas en Program.cs");
        Ui.Ok("Sin tocar:  los cuatro receptores, ServicioPedidos y las escenas 1–19: la protección vive en la entrada, no en cada manejador");

        Ui.Paso("En SQL, con un broker de verdad");
        Ui.Info("BandejaDeEntrada (Receptor, EventoId, ProcesadoEn) con PRIMARY KEY (Receptor, EventoId),");
        Ui.Info("insertada en la MISMA transacción que el efecto (el UPDATE del stock): si el INSERT choca con la PK, ya se procesó.");
        Ui.Nota("Falta DC23 (bandeja de SALIDA) y la cola de mensajes muertos (R19): llegan con las liquidaciones, donde mueven dinero.");
    }

    private async Task<(int Stock, int Pedidos)> Entregar(BandejaDeEntrada? bandeja, CancellationToken ct)
    {
        var bus = new BusEnMemoria(bandeja);
        var inventario = new Inventario(variantes);
        var analitica = new AnaliticaVentas(catalogo, geografia, agrupadores);
        bus.Suscribir<PedidoEnviado>("Inventario", inventario.AlEnviarseUnPedido);
        bus.Suscribir<PedidoCreado>("Analítica", analitica.AlCrearseUnPedido);

        var creado = new PedidoCreado(201, 6, 873.97m);
        var enviado = new PedidoEnviado(201, 6, [(2, 2)], [(2, 2)]);
        for (var i = 0; i < 2; i++)
        {
            await bus.PublicarAsync(creado, ct);
            await bus.PublicarAsync(enviado, ct);
        }
        await bus.EsperarInactivoAsync(ct);
        return (await inventario.StockDeAsync(2, ct), analitica.Resumen().Sum(r => r.Pedidos));
    }
}
