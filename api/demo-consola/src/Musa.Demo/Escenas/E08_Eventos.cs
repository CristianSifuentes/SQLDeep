using Musa.Demo.Aplicacion;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Escenas;

public sealed class E08_Eventos(ServicioPedidos pedidos, IBusDeEventos bus, Inventario inventario) : IEscena
{
    public int Numero => 8;
    public string Titulo => "Programación basada en eventos: event, delegados y bus de mensajes";
    public string Idea => "Quien produce un hecho lo anuncia; quien le interesa reacciona. No se conocen entre sí.";
    public string Analogia => "Hormonas: la glándula la libera a la sangre; solo reaccionan las células con el receptor adecuado.";
    public (string, string) Entrevista => (
        "¿Diferencia entre un event de C# y un bus de mensajes?",
        "El event es en memoria y síncrono, dentro de un objeto (Pedido.EstadoCambiado). El bus desacopla "
        + "módulos o servicios con una cola: el que publica no espera, y los receptores pueden fallar o reintentar aparte.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var stockAntes = await inventario.StockDeAsync(2, ct);

        Ui.Paso("Ventas crea un pedido: cliente 6 (Premium, Chile) compra 2 acuarelas + 1 xilografía en Providencia");
        var r = await pedidos.CrearAsync(new SolicitudPedido(6, 5, 5, [(2, 2), (33, 1)]), ct);
        if (!r.Exito) { Ui.Mal(r.Error!); return; }
        var pedido = r.Valor!;

        // event de C#: suscripción local, síncrona, al objeto concreto
        pedido.EstadoCambiado += (_, e) => Ui.Hormona($"event Pedido.EstadoCambiado: {e.Anterior} → {e.Nuevo}");

        Ui.Ok($"Pedido #{pedido.PedidoId} guardado · subtotal {Ui.Dinero(pedido.Subtotal)} − {Ui.Dinero(pedido.Descuento)} = {Ui.Dinero(pedido.Total)}");
        Ui.Info("Ventas publicó PedidoCreado y siguió su camino (no esperó a nadie)…");
        await bus.EsperarInactivoAsync(ct);

        Ui.Paso("Ventas envía el pedido → publica PedidoEnviado");
        var envio = await pedidos.EnviarAsync(pedido.PedidoId, ct);
        if (!envio.Exito) { Ui.Mal(envio.Error!); return; }
        await bus.EsperarInactivoAsync(ct);

        Ui.Info($"Stock de la acuarela (producto 2): {stockAntes} → {await inventario.StockDeAsync(2, ct)}");
        Ui.Nota("ServicioPedidos no tiene ninguna referencia a Inventario ni a Notificaciones.");
    }
}
