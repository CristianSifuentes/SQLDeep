using System.Diagnostics;
using System.Text;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 42 · observabilidad: seguir un pedido de punta a punta. Primero la CARACTERIZACIÓN de lo que no puede cambiar:
/// sin nadie que escuche trazas, el bus funciona igual; y el v1 que ya está grabado se sigue leyendo.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class ObservabilidadTests
{
    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Sin_quien_escuche_trazas_el_bus_entrega_igual()
    {
        Assert.Null(Activity.Current);
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var recibidos = new List<int>();
        bus.Suscribir<PedidoCreado>("A", (e, _) => { lock (recibidos) recibidos.Add(e.PedidoId); return Task.CompletedTask; });

        for (var i = 1; i <= 5; i++) await bus.PublicarAsync(new PedidoCreado(i, 6, i));
        await bus.EsperarInactivoAsync();

        Assert.Equal([1, 2, 3, 4, 5], recibidos);
    }

    [Theory]
    [InlineData("PedidoCreado")]
    [InlineData("PedidoEnviado")]
    [InlineData("SubPedidoEnviado")]
    public void El_v1_grabado_se_sigue_leyendo(string tipo)
    {
        var t = typeof(PedidoCreado).Assembly.GetType($"Musa.Contratos.{tipo}")!;
        var h = (IHormona)ContratoHormonas.Leer(t, Encoding.UTF8.GetBytes(Grabaciones.Leer($"hormona-{tipo}.v1.json")));

        Assert.StartsWith("0b9c3f1e", h.EventoId.ToString());
    }
}
