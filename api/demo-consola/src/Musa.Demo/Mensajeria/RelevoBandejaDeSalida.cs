namespace Musa.Demo.Mensajeria;

/// <summary>
/// Escena 32 · el relevo de la bandeja de salida como un proceso que da vueltas. El caso de uso ya intenta publicar
/// enseguida (escena 27); esto es la red de seguridad: cada «intervalo» despacha lo que quedó pendiente (el broker estaba
/// caído, el proceso se reinició). No depende de Microsoft.Extensions.Hosting: un BackgroundService lo envuelve en una
/// línea donde haya un host (Musa.Notificaciones), y el demo lo corre como una tarea más.
/// </summary>
public sealed class RelevoBandejaDeSalida(BandejaDeSalida bandeja, IBusDeEventos bus, TimeSpan intervalo, TimeProvider? reloj = null)
{
    public int Vueltas { get; private set; }

    public async Task CorrerAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(intervalo, reloj ?? TimeProvider.System);
        try
        {
            do
            {
                Vueltas++;
                await bandeja.DespacharAsync(bus, ct); // seguro de repetir: lo publicado ya no está en la bandeja
            }
            while (await timer.WaitForNextTickAsync(ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // apagado ordenado: lo que no salió sigue en la bandeja para la próxima vez
        }
    }
}
