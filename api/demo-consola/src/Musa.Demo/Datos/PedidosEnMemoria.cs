using System.Collections.Concurrent;
using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

public sealed class PedidosEnMemoria : IRepositorioPedidos
{
    private readonly ConcurrentDictionary<int, Pedido> _pedidos = new();
    private int _ultimoId = 100; // Musa ya tiene 100 pedidos: seguimos desde el 101

    public int SiguienteId() => Interlocked.Increment(ref _ultimoId);

    public Task GuardarAsync(Pedido pedido, CancellationToken ct = default)
    {
        _pedidos[pedido.PedidoId] = pedido;
        return Task.CompletedTask;
    }

    public Pedido? Obtener(int pedidoId) => _pedidos.GetValueOrDefault(pedidoId);

    public IReadOnlyList<Pedido> Todos() => _pedidos.Values.OrderBy(p => p.PedidoId).ToList();
}
