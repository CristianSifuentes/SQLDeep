using System.Threading.Channels;
using Musa.Demo.Dominio;

namespace Musa.Demo.Mensajeria;

// Hormonas de integración: lo que una célula publica para quien quiera escuchar.
// SubdivisionEnvioId llegó con la escena 12: es opcional al final, así los receptores viejos no cambian.
// Moneda llegó con la escena 16, con la misma regla. Un evento sin moneda está en la moneda base (lector tolerante).
// EventoId llegó con la escena 20 (DC21) sin tocar ningún constructor: nace solo, viaja con el evento y un duplicado lo repite.
public sealed record PedidoCreado(int PedidoId, int ClienteId, decimal Total, int? SubdivisionEnvioId = null,
                                  string? Moneda = null) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
    public Dinero TotalConMoneda => new(Total, Moneda ?? Dinero.MonedaBase);
}

// Variantes llegó con la escena 14, con la misma regla: se AGREGA un campo opcional al final; Lineas no se renombra ni se quita.
// Un receptor viejo sigue leyendo Lineas (por producto); uno nuevo lee Variantes. En un bus real (JSON) agregar es
// compatible, renombrar o quitar no lo es.
public sealed record PedidoEnviado(int PedidoId, int ClienteId, IReadOnlyList<(int ProductoId, int Cantidad)> Lineas,
                                   IReadOnlyList<(int VarianteId, int Cantidad)>? Variantes = null) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
}

// Escena 25 · R17. Una hormona NUEVA en vez de cambiar el significado de la vieja: PedidoEnviado sigue diciendo
// "salió el pedido entero" y llega una sola vez; SubPedidoEnviado dice "salió la parte de este vendedor".
// Quien quiera enterarse por partes se suscribe a la nueva; nadie que ya escuchaba se entera de nada distinto.
public sealed record SubPedidoEnviado(int PedidoId, int ClienteId, int VendedorId,
                                      IReadOnlyList<(int VarianteId, int Cantidad)> Variantes) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
}

public interface IBusDeEventos
{
    void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador);
    ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull;
    Task EsperarInactivoAsync(CancellationToken ct = default);
}

/// <summary>
/// Torrente sanguíneo: una cola (Channel) en memoria. Quien publica no espera a los receptores
/// ni sabe cuántos hay. En producción esto sería RabbitMQ, Azure Service Bus, Kafka…
/// Escena 20: con una BandejaDeEntrada, cada receptor procesa cada hormona una sola vez aunque llegue repetida (R18).
/// Sin ella (null), el bus se comporta como antes: es la forma de mostrar el problema.
/// </summary>
public sealed class BusEnMemoria : IBusDeEventos
{
    private readonly BandejaDeEntrada? _bandeja;

    private readonly Channel<object> _cola = Channel.CreateUnbounded<object>(new UnboundedChannelOptions { SingleReader = true });
    private readonly List<(string Receptor, Type Tipo, Func<object, CancellationToken, Task> Manejar)> _receptores = [];
    private readonly Lock _candado = new();
    private int _pendientes;

    public BusEnMemoria(BandejaDeEntrada? bandeja = null)
    {
        _bandeja = bandeja;
        _ = Task.Run(BombearAsync);
    }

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
                var hormona = evento as IHormona;
                if (_bandeja is not null && hormona is not null && !_bandeja.PrimeraVez(receptor, hormona.EventoId))
                {
                    Ui.Nota($"{receptor} ignoró un duplicado de {evento.GetType().Name} ({hormona.EventoId.ToString()[..8]})");
                    continue;
                }
                try { await manejar(evento, CancellationToken.None); }
                catch (Exception ex)
                {
                    if (_bandeja is not null && hormona is not null) _bandeja.Olvidar(receptor, hormona.EventoId); // se podrá reintentar
                    Ui.Mal($"{receptor} falló con {evento.GetType().Name}: {ex.Message}");
                }
                // Un receptor que falla no tumba a los demás ni al que publicó.
            }
            Interlocked.Decrement(ref _pendientes);
        }
    }
}
