using System.Threading.Channels;
using Musa.Demo.Dominio;

namespace Musa.Demo.Mensajeria;

// Hormonas de integración: lo que una célula publica para quien quiera escuchar.
// SubdivisionEnvioId llegó con la escena 12: es opcional al final, así los receptores viejos no cambian.
// Moneda llegó con la escena 16, con la misma regla. Un evento sin moneda está en la moneda base (lector tolerante).
public sealed record PedidoCreado(int PedidoId, int ClienteId, decimal Total, int? SubdivisionEnvioId = null,
                                  string? Moneda = null)
{
    public Dinero TotalConMoneda => new(Total, Moneda ?? Dinero.MonedaBase);
}

// Variantes llegó con la escena 14, con la misma regla: se AGREGA un campo opcional al final; Lineas no se renombra ni se quita.
// Un receptor viejo sigue leyendo Lineas (por producto); uno nuevo lee Variantes. En un bus real (JSON) agregar es
// compatible, renombrar o quitar no lo es.
public sealed record PedidoEnviado(int PedidoId, int ClienteId, IReadOnlyList<(int ProductoId, int Cantidad)> Lineas,
                                   IReadOnlyList<(int VarianteId, int Cantidad)>? Variantes = null);

public interface IBusDeEventos
{
    void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador);
    ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull;
    Task EsperarInactivoAsync(CancellationToken ct = default);
}

/// <summary>
/// Torrente sanguíneo: una cola (Channel) en memoria. Quien publica no espera a los receptores
/// ni sabe cuántos hay. En producción esto sería RabbitMQ, Azure Service Bus, Kafka…
/// </summary>
public sealed class BusEnMemoria : IBusDeEventos
{
    private readonly Channel<object> _cola = Channel.CreateUnbounded<object>(new UnboundedChannelOptions { SingleReader = true });
    private readonly List<(string Receptor, Type Tipo, Func<object, CancellationToken, Task> Manejar)> _receptores = [];
    private readonly Lock _candado = new();
    private int _pendientes;

    public BusEnMemoria() => _ = Task.Run(BombearAsync);

    public void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador)
    {
        lock (_candado)
            _receptores.Add((receptor, typeof(T), (evento, ct) => manejador((T)evento, ct)));
    }

    public ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull
    {
        Interlocked.Increment(ref _pendientes);
        return _cola.Writer.WriteAsync(evento, ct);
    }

    public async Task EsperarInactivoAsync(CancellationToken ct = default)
    {
        while (Volatile.Read(ref _pendientes) > 0)
            await Task.Delay(20, ct);
    }

    private async Task BombearAsync()
    {
        await foreach (var evento in _cola.Reader.ReadAllAsync())
        {
            List<(string Receptor, Type Tipo, Func<object, CancellationToken, Task> Manejar)> copia;
            lock (_candado) copia = [.. _receptores.Where(r => r.Tipo == evento.GetType())];

            foreach (var (receptor, _, manejar) in copia)
            {
                try { await manejar(evento, CancellationToken.None); }
                catch (Exception ex) { Ui.Mal($"{receptor} falló con {evento.GetType().Name}: {ex.Message}"); }
                // Un receptor que falla no tumba a los demás ni al que publicó.
            }
            Interlocked.Decrement(ref _pendientes);
        }
    }
}
