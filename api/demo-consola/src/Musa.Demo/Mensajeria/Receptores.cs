using System.Collections.Concurrent;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Mensajeria;

/// <summary>
/// Célula Inventario: dueña del stock. Ventas nunca la llama; solo escucha la hormona PedidoEnviado.
/// Escena 14: el stock es por VARIANTE (el A4 y el A3 se agotan por separado). Como la variante única hereda
/// el id del producto, StockDeAsync(2) sigue respondiendo lo mismo que antes para los productos de siempre.
/// </summary>
public sealed class Inventario(ILectorVariantes variantes)
{
    private readonly ConcurrentDictionary<int, int> _stock = new();

    public async Task<int> StockDeAsync(int varianteId, CancellationToken ct = default)
    {
        await CargarSiHaceFaltaAsync(ct);
        return _stock.GetValueOrDefault(varianteId);
    }

    public async Task AlEnviarseUnPedido(PedidoEnviado e, CancellationToken ct)
    {
        await CargarSiHaceFaltaAsync(ct);
        // Lector tolerante: si el evento trae variantes las usa; si es un evento viejo, cada producto es su variante única.
        var lineas = e.Variantes ?? [.. e.Lineas.Select(l => (VarianteId: l.ProductoId, l.Cantidad))];
        foreach (var (varianteId, cantidad) in lineas)
        {
            var restante = _stock.AddOrUpdate(varianteId, 0, (_, actual) => actual - cantidad);
            Ui.Hormona($"Inventario ← PedidoEnviado #{e.PedidoId}: variante {varianteId} −{cantidad} → quedan {restante}");
            if (restante < 20) Ui.Nota($"Inventario: stock bajo de la variante {varianteId} ({restante}).");
        }
    }

    private async Task CargarSiHaceFaltaAsync(CancellationToken ct)
    {
        if (!_stock.IsEmpty) return;
        foreach (var v in await variantes.VariantesAsync(ct))
            _stock.TryAdd(v.VarianteId, v.Stock);
    }
}

/// <summary>Célula Notificaciones: escucha hormonas y avisa al cliente por el canal que toque.</summary>
public sealed class Notificaciones(ILectorCatalogo catalogo, IEnumerable<Notificador> canales)
{
    public async Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        // Escena 34: un cliente que no existe no va a aparecer por reintentar. Se dice con nombre, y la política decide.
        var cliente = (await catalogo.ClientesAsync(ct)).FirstOrDefault(c => c.ClienteId == e.ClienteId)
                      ?? throw new FallaPermanente($"el cliente {e.ClienteId} no existe");
        Ui.Hormona($"Notificaciones ← PedidoCreado #{e.PedidoId}");
        foreach (var canal in canales) // late binding: cada canal responde a su manera
            canal.Notificar(cliente, $"recibimos tu pedido #{e.PedidoId} por {Ui.Dinero(e.TotalConMoneda)}");
    }
}

/// <summary>Célula que llega DESPUÉS (escena 10): se suscribe sin tocar Ventas.</summary>
public sealed class ProgramaLealtad
{
    /// <summary>Escena 26 · R15: «1 punto cada 100» siempre fue en la moneda base. Ahora lo dice.</summary>
    public static readonly Umbral PuntoCadaBase = Umbral.EnBase("Lealtad: 1 punto cada", 100m);
    private readonly Umbral _puntoCada;

    // El constructor público no cambió: la escena 10 sigue viendo «(nada)». Otra moneda entra por la fábrica.
    public ProgramaLealtad() : this(PuntoCadaBase) { }
    private ProgramaLealtad(Umbral puntoCada) => _puntoCada = puntoCada;
    public static ProgramaLealtad ConUmbral(Umbral puntoCada) => new(puntoCada);
    private readonly ConcurrentDictionary<int, int> _puntos = new();

    public Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        // "Un punto por cada 100" siempre quiso decir 100 en la moneda base: 100 CLP no valen un punto.
        var cada = _puntoCada.En(e.TotalConMoneda.Moneda);
        if (!cada.Exito)
        {
            Ui.Nota($"Lealtad ← PedidoCreado #{e.PedidoId}: sin tipo de cambio no se otorgan puntos por {e.TotalConMoneda}.");
            return Task.CompletedTask;
        }
        var ganados = (int)(e.Total / cada.Valor!.Monto);
        var total = _puntos.AddOrUpdate(e.ClienteId, ganados, (_, p) => p + ganados);
        Ui.Hormona($"Lealtad ← PedidoCreado #{e.PedidoId}: +{ganados} puntos al cliente {e.ClienteId} (total {total})");
        return Task.CompletedTask;
    }
}
