using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 38 · R2, los puertos fuera de Datos/. Primero la CARACTERIZACIÓN: hoy Aplicación, Mensajería, Curación y
/// Liquidaciones ya dependen solo de INTERFACES de Datos/, nunca de una clase concreta. Eso no puede cambiar.
/// </summary>
public class PuertosTests
{
    private static readonly string[] Consumidores =
        ["Musa.Demo.Aplicacion", "Musa.Demo.Mensajeria", "Musa.Demo.Curacion", "Musa.Demo.Liquidaciones"];

    private static IEnumerable<(Type Consumidor, Type Usado)> UsosDe(string espacio) =>
        from t in typeof(Pedido).Assembly.GetTypes()
        where Consumidores.Any(c => t.Namespace?.StartsWith(c) == true)
        from usado in NucleoLimpioTests.Referencias(t)
        where usado.Namespace == espacio
        select (NucleoLimpioTests.RaizDe(t), usado);

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public void Los_consumidores_solo_usan_interfaces_de_Datos() =>
        Assert.Empty(UsosDe("Musa.Demo.Datos").Where(u => !u.Usado.IsInterface).Select(u => $"{u.Consumidor.Name} → {u.Usado.Name}").Distinct());
}
