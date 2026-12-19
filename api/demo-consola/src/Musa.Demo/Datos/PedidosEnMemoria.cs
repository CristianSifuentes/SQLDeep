using System.Collections.Concurrent;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Datos;

public sealed class PedidosEnMemoria : IRepositorioPedidos
{
    private readonly ConcurrentDictionary<int, Pedido> _pedidos = new();
    private int _ultimoId = 200; // Musa ya tiene 200 pedidos (MAX(PedidoID)): seguimos desde el 201
    private readonly Lock _transaccion = new();

    public BandejaDeSalida BandejaDeSalida { get; } = new();

    public int SiguienteId() => Interlocked.Increment(ref _ultimoId);

    /// <summary>Una "transacción": el pedido y sus hormonas entran juntos o no entra nada. En SQL: INSERT/UPDATE Pedidos e
    /// INSERT BandejaDeSalida con la misma conexión y la misma transacción.</summary>
    public Task GuardarAsync(Pedido pedido, IReadOnlyList<IHormona>? hormonas = null, CancellationToken ct = default)
    {
        lock (_transaccion)
        {
            _pedidos[pedido.PedidoId] = pedido;
            if (hormonas is { Count: > 0 }) BandejaDeSalida.Encolar(hormonas);
        }
        return Task.CompletedTask;
    }

    public Pedido? Obtener(int pedidoId) => _pedidos.GetValueOrDefault(pedidoId);

    public IReadOnlyList<Pedido> Todos() => _pedidos.Values.OrderBy(p => p.PedidoId).ToList();
}
