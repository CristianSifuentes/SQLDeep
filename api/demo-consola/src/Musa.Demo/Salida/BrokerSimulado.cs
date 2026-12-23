using Musa.Demo.Mensajeria;

namespace Musa.Demo.Salida;

/// <summary>
/// Escena 27 · un broker (RabbitMQ, Service Bus…) visto desde fuera: a veces no está, y a veces recibe el mensaje y la
/// confirmación no llega. Envuelve al bus en memoria para provocar esas dos fallas a voluntad, como PasarelaPagosSimulada.
/// </summary>
public sealed class BrokerSimulado(IBusDeEventos interno) : IBusDeEventos
{
    public int FallarProximas { get; set; }
    public bool PublicarSinConfirmar { get; set; }

    public void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador) => interno.Suscribir(receptor, manejador);
    public Task EsperarInactivoAsync(CancellationToken ct = default) => interno.EsperarInactivoAsync(ct);

    public async ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull
    {
        if (FallarProximas > 0)
        {
            FallarProximas--;
            throw new InvalidOperationException("broker no disponible");
        }
        await interno.PublicarAsync(evento, ct);
        if (PublicarSinConfirmar)
        {
            PublicarSinConfirmar = false;
            throw new TimeoutException("se publicó, pero la confirmación no llegó");
        }
    }
}
