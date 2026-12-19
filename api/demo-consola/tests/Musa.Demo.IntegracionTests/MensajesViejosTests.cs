using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using RabbitMQ.Client;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Escena 33 · el día del despliegue: en la cola quedan mensajes v0 (los publicó la versión anterior) y el consumidor ya es
/// el nuevo. Se publica el cuerpo v0 GRABADO, byte a byte, como lo haría el publicador viejo, y el lector nuevo lo entiende.
/// </summary>
public sealed class MensajesViejosTests(RabbitMqReal rabbit) : IClassFixture<RabbitMqReal>
{
    [FactConDocker]
    public async Task Un_PedidoEnviado_v0_que_quedo_en_la_cola_lo_entiende_el_consumidor_nuevo()
    {
        var amqp = new Uri(rabbit.Contenedor.GetConnectionString());
        var prefijo = $"viejos-{Guid.NewGuid():N}";
        await using var bus = await BusRabbitMq.ConectarAsync(amqp, new BandejaDeEntrada(), prefijo: prefijo);
        var recibido = new TaskCompletionSource<PedidoEnviado>();
        bus.Suscribir<PedidoEnviado>("Inventario", (e, _) => { recibido.TrySetResult(e); return Task.CompletedTask; });

        // El publicador viejo: Type = nombre del tipo C#, sin «musa-version», cuerpo con Item1/Item2.
        await using (var conexion = await new ConnectionFactory { Uri = amqp }.CreateConnectionAsync())
        await using (var canal = await conexion.CreateChannelAsync())
        {
            var v0 = System.Text.Encoding.UTF8.GetBytes(ContratosGrabados.Leer("hormona-PedidoEnviado.v0.json"));
            var props = new BasicProperties { Type = "PedidoEnviado", MessageId = "0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c02", Persistent = true };
            await canal.BasicPublishAsync($"{prefijo}.hormonas", "PedidoEnviado", mandatory: false, props, v0);
        }

        var e = await recibido.Task.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Equal(951, e.PedidoId);
        Assert.Equal([(22, 2), (33, 1)], e.Lineas);
        Assert.Equal([(22, 2), (1004, 1)], e.Variantes!);
    }
}
