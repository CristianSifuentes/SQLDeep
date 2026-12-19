using System.Collections.Concurrent;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Mensajeria;

/// <summary>Célula Inventario: dueña del stock. Ventas nunca la llama; solo escucha la hormona PedidoEnviado.</summary>
public sealed class Inventario(ILectorCatalogo catalogo)
{
    private readonly ConcurrentDictionary<int, int> _stock = new();

    public async Task<int> StockDeAsync(int productoId, CancellationToken ct = default)
    {
        await CargarSiHaceFaltaAsync(ct);
        return _stock.GetValueOrDefault(productoId);
    }

    public async Task AlEnviarseUnPedido(PedidoEnviado e, CancellationToken ct)
    {
        await CargarSiHaceFaltaAsync(ct);
        foreach (var (productoId, cantidad) in e.Lineas)
        {
            var restante = _stock.AddOrUpdate(productoId, 0, (_, actual) => actual - cantidad);
            Ui.Hormona($"Inventario ← PedidoEnviado #{e.PedidoId}: producto {productoId} −{cantidad} → quedan {restante}");
            if (restante < 20) Ui.Nota($"Inventario: stock bajo del producto {productoId} ({restante}).");
        }
    }

    private async Task CargarSiHaceFaltaAsync(CancellationToken ct)
    {
        if (!_stock.IsEmpty) return;
        foreach (var p in await catalogo.ProductosAsync(ct))
            _stock.TryAdd(p.ProductoId, p.Stock);
    }
}

/// <summary>Célula Notificaciones: escucha hormonas y avisa al cliente por el canal que toque.</summary>
public sealed class Notificaciones(ILectorCatalogo catalogo, IEnumerable<Notificador> canales)
{
    public async Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        var cliente = (await catalogo.ClientesAsync(ct)).First(c => c.ClienteId == e.ClienteId);
        Ui.Hormona($"Notificaciones ← PedidoCreado #{e.PedidoId}");
        foreach (var canal in canales) // late binding: cada canal responde a su manera
            canal.Notificar(cliente, $"recibimos tu pedido #{e.PedidoId} por {Ui.Dinero(e.Total)}");
    }
}

/// <summary>Célula que llega DESPUÉS (escena 10): se suscribe sin tocar Ventas.</summary>
public sealed class ProgramaLealtad
{
    private readonly ConcurrentDictionary<int, int> _puntos = new();

    public Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        var ganados = (int)(e.Total / 100m);
        var total = _puntos.AddOrUpdate(e.ClienteId, ganados, (_, p) => p + ganados);
        Ui.Hormona($"Lealtad ← PedidoCreado #{e.PedidoId}: +{ganados} puntos al cliente {e.ClienteId} (total {total})");
        return Task.CompletedTask;
    }
}
