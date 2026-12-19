using System.Collections.Concurrent;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Curacion;

/// <summary>
/// Escena 22 · "Más vendidos" es una PROYECCIÓN: una vista que se calcula escuchando hormonas, nunca una columna
/// (EsBestseller) en Productos. Por eso se puede tirar y reconstruir desde la fuente de verdad, y nunca escribe
/// en catálogo ni en pedidos. Escucha PedidoEnviado (lo vendido y despachado), en silencio: no ensucia la consola.
/// Con un broker, la bandeja de entrada (escena 20) la protege de duplicados igual que a los demás receptores.
/// </summary>
public sealed class Tendencias
{
    private readonly ConcurrentDictionary<int, int> _unidadesPorProducto = new();

    public Task AlEnviarseUnPedido(PedidoEnviado e, CancellationToken ct)
    {
        foreach (var (productoId, cantidad) in e.Lineas)
            _unidadesPorProducto.AddOrUpdate(productoId, cantidad, (_, actual) => actual + cantidad);
        return Task.CompletedTask;
    }

    public IReadOnlyList<(int ProductoId, int Unidades)> MasVendidos(int cuantos) =>
        [.. _unidadesPorProducto.OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(cuantos).Select(p => (p.Key, p.Value))];

    /// <summary>Tirar y reconstruir: desde los pedidos despachados (la fuente de verdad), sin tocarlos.</summary>
    public static Tendencias Reconstruir(IEnumerable<Pedido> pedidos)
    {
        var nueva = new Tendencias();
        foreach (var p in pedidos.Where(p => p.Estado is EstadoPedido.Enviado or EstadoPedido.Completado))
            nueva.AlEnviarseUnPedido(new PedidoEnviado(p.PedidoId, p.ClienteId,
                [.. p.Lineas.Select(l => (l.ProductoId, l.Cantidad))]), CancellationToken.None);
        return nueva;
    }
}

/// <summary>
/// Una colección curada: una selección editorial con autor y fechas (una exposición tiene inicio y fin).
/// Patrocinada = alguien pagó por el lugar (un "Boost" de Artsper): se etiqueta siempre, nunca se mezcla en silencio con lo editorial.
/// Solo guarda IDs: si un producto deja de existir, la colección lo omite; el catálogo nunca se entera de que fue curado.
/// </summary>
public sealed record Coleccion(int ColeccionId, string Titulo, string Curador, DateTimeOffset Desde, DateTimeOffset Hasta,
                               IReadOnlyList<int> ProductoIds, bool Patrocinada = false)
{
    public bool VigenteEn(DateTimeOffset momento) => Desde <= momento && momento < Hasta;

    public IReadOnlyList<Producto> Visibles(IEnumerable<Producto> catalogo)
    {
        var porId = catalogo.ToDictionary(p => p.ProductoId);
        return [.. ProductoIds.Where(porId.ContainsKey).Select(id => porId[id])];
    }

    public string Etiqueta => Patrocinada ? $"{Titulo} · PATROCINADA" : Titulo;
}
