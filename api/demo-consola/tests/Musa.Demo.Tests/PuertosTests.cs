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

    // ── Funciones de aptitud de R2: los puertos viven del lado de quien los usa ───────────

    private static Type[] TiposDe(string espacio) => [.. typeof(Pedido).Assembly.GetTypes().Where(t => t.Namespace == espacio && !t.IsNested)];

    [Fact] // Los consumidores ya no ven Datos/ para nada: piden por un puerto y no saben quién lo cumple
    public void Los_consumidores_no_referencian_Datos() =>
        Assert.Empty(UsosDe("Musa.Demo.Datos").Select(u => $"{u.Consumidor.Name} → {u.Usado.Name}").Distinct());

    [Fact]
    public void Datos_solo_implementa_no_declara_puertos() =>
        Assert.Empty(TiposDe("Musa.Demo.Datos").Where(t => t.IsInterface).Select(t => t.Name));

    [Fact] // Cada puerto tiene al menos una implementación en Datos/ (memoria o SQL)
    public void Cada_puerto_tiene_quien_lo_cumpla()
    {
        var implementaciones = TiposDe("Musa.Demo.Datos").Where(t => t.IsClass).SelectMany(t => t.GetInterfaces()).ToHashSet();
        Assert.Empty(TiposDe("Musa.Demo.Puertos").Where(p => p.IsInterface && !implementaciones.Contains(p)).Select(p => p.Name));
    }

    [Fact] // Y los puertos no miran hacia afuera: no conocen Datos ni Salida
    public void Los_puertos_no_dependen_de_quien_los_implementa() =>
        Assert.Empty(TiposDe("Musa.Demo.Puertos").SelectMany(NucleoLimpioTests.Referencias)
                                               .Where(t => t.Namespace is "Musa.Demo.Datos" or "Musa.Demo.Salida").Select(t => t.Name).Distinct());
}
