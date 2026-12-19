using Musa.Demo.Dominio;

namespace Musa.Demo.Aplicacion;

/// <summary>
/// Escena 21 · el riesgo escondido de R16 no está en el pedido, está en los REPORTES: el día que existan pedidos en línea,
/// un JOIN interno con Sucursales los hace desaparecer sin ningún error. Este reporte usa la versión LEFT JOIN y
/// pone los pedidos sin sucursal en su propia fila. Función de aptitud: la suma del reporte es la suma de los pedidos.
/// </summary>
public static class ReporteVentasPorSucursal
{
    public const string EnLinea = "En línea (sin sucursal)";

    /// <summary>✗ Lo que haría un INNER JOIN: solo sobreviven los pedidos que tienen sucursal.</summary>
    public static IReadOnlyList<(string Sucursal, int Pedidos, decimal Total)> ConJoinInterno(IEnumerable<Pedido> pedidos, IEnumerable<Sucursal> sucursales) =>
        [.. from p in pedidos
            join s in sucursales on p.SucursalId equals s.SucursalId
            group p by s.NombreSucursal into g
            orderby g.Key
            select (g.Key, g.Count(), g.Sum(p => p.Total))];

    /// <summary>✓ LEFT JOIN: todo pedido aparece, con o sin sucursal.</summary>
    public static IReadOnlyList<(string Sucursal, int Pedidos, decimal Total)> Calcular(IEnumerable<Pedido> pedidos, IEnumerable<Sucursal> sucursales)
    {
        var nombres = sucursales.ToDictionary(s => s.SucursalId, s => s.NombreSucursal);
        return [.. pedidos
            .GroupBy(p => p.SucursalId is int id ? nombres.GetValueOrDefault(id, $"Sucursal #{id}") : EnLinea)
            .OrderBy(g => g.Key == EnLinea).ThenBy(g => g.Key)
            .Select(g => (g.Key, g.Count(), g.Sum(p => p.Total)))];
    }
}
