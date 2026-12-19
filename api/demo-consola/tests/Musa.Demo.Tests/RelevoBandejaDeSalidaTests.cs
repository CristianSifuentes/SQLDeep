using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>Escena 32 · el relevo periódico: la red de seguridad de la bandeja de salida cuando el broker estuvo caído.</summary>
public class RelevoBandejaDeSalidaTests
{
    [Fact]
    public async Task Cuando_el_broker_vuelve_el_relevo_vacia_la_bandeja_solo()
    {
        var broker = new BrokerSimulado(new BusEnMemoria()) { FallarProximas = 2 };
        var recibidas = new List<int>();
        broker.Suscribir<PedidoCreado>("Prueba", (e, _) => { lock (recibidas) recibidas.Add(e.PedidoId); return Task.CompletedTask; });
        var bandeja = new BandejaDeSalida();
        bandeja.Encolar([new PedidoCreado(901, 6, 10m), new PedidoCreado(902, 6, 20m)]);
        using var apagar = new CancellationTokenSource();

        var relevo = new RelevoBandejaDeSalida(bandeja, broker, TimeSpan.FromMilliseconds(10));
        var corriendo = relevo.CorrerAsync(apagar.Token);
        for (var i = 0; i < 200 && bandeja.Pendientes.Count > 0; i++) await Task.Delay(10);
        await broker.EsperarInactivoAsync();
        apagar.Cancel();
        await corriendo; // se apaga sin lanzar

        Assert.Empty(bandeja.Pendientes);
        Assert.Equal([901, 902], recibidas);
        Assert.True(relevo.Vueltas >= 3); // dos vueltas fallaron, otra publicó
    }

    [Fact] // Apagar a mitad no pierde nada: lo que no salió sigue en la bandeja
    public async Task Apagarlo_deja_lo_pendiente_en_la_bandeja()
    {
        var broker = new BrokerSimulado(new BusEnMemoria()) { FallarProximas = int.MaxValue };
        var bandeja = new BandejaDeSalida();
        bandeja.Encolar([new PedidoCreado(903, 6, 10m)]);
        using var apagar = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));

        await new RelevoBandejaDeSalida(bandeja, broker, TimeSpan.FromHours(1)).CorrerAsync(apagar.Token);

        Assert.Single(bandeja.Pendientes);
    }
}
