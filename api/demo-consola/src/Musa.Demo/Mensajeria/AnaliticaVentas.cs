using System.Collections.Concurrent;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Mensajeria;

/// <summary>
/// Célula nueva (escena 12): escucha PedidoCreado y mantiene su propio resumen de ventas por ubicación.
/// Ventas no sabe que existe; Analítica no modifica pedidos. Solo comparten la hormona.
/// </summary>
public sealed class AnaliticaVentas(ILectorCatalogo catalogo, ILectorGeografia geografia,
                                    IEnumerable<IAgrupadorGeografico> agrupadores)
{
    // Escena 16: la clave incluye la moneda. Sumar USD con CLP en el mismo total sería un número sin sentido.
    private readonly ConcurrentDictionary<(string Ubicacion, string Moneda), (int Pedidos, Dinero Total)> _ventas = new();

    public async Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        var cliente = (await catalogo.ClientesAsync(ct)).First(c => c.ClienteId == e.ClienteId);
        var subdivision = e.SubdivisionEnvioId is int id
            ? (await geografia.SubdivisionesAsync(ct)).FirstOrDefault(s => s.SubdivisionId == id)
            : null;

        // Si sabemos a qué subdivisión va, el país es el de esa subdivisión; si no, el del cliente.
        var paisId = subdivision?.PaisId ?? cliente.PaisId;
        var pais = (await catalogo.PaisesAsync(ct)).First(p => p.PaisId == paisId);

        var ubicacion = new UbicacionVenta(pais, subdivision);
        var clave = agrupadores.First(a => a.Aplica(ubicacion)).Clave(ubicacion);

        var total = e.TotalConMoneda;
        _ventas.AddOrUpdate((clave, total.Moneda), (1, total), (_, v) => (v.Pedidos + 1, v.Total + total));
        Ui.Hormona($"Analítica ← PedidoCreado #{e.PedidoId}: {clave}");
    }

    public IReadOnlyList<(string Ubicacion, int Pedidos, Dinero Total)> Resumen() =>
        [.. _ventas.OrderBy(v => v.Key.Ubicacion).ThenBy(v => v.Key.Moneda).Select(v => (v.Key.Ubicacion, v.Value.Pedidos, v.Value.Total))];
}
