using Microsoft.Extensions.Hosting;
using Musa.Demo;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Notificaciones;

/// <summary>
/// El adaptador entre el host y la célula: conecta el bus de RabbitMQ y suscribe Notificaciones con el MISMO nombre de
/// receptor que usa el demo. Por eso la cola es la misma: si los dos procesos se suscriben, compiten por los mensajes
/// (consumidores en competencia) y cada aviso lo procesa uno solo.
/// Escena 35: con MUSA_BANDEJA la bandeja de entrada es una tabla compartida, y se pueden correr varias instancias: un
/// duplicado que le llegue a otra también se detecta. Sin ella, la bandeja vive en la memoria de este proceso (una instancia).
/// </summary>
public sealed class ReceptorRemoto(Uri amqp, IBandejaDeEntrada bandeja, Demo.Mensajeria.Notificaciones notificaciones) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var bus = await BusRabbitMq.ConectarAsync(amqp, bandeja, new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(50),
                                                                                       PoliticaDeReintentos.FallaDeclaradaPermanente),
                                                              ct: stoppingToken);
        bus.Suscribir<PedidoCreado>("Notificaciones", notificaciones.AlCrearseUnPedido);
        Ui.Ok($"Notificaciones escuchando en otro proceso (pid {Environment.ProcessId})");
        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { Ui.Info("Notificaciones: apagado ordenado"); }
    }
}
