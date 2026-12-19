using System.Diagnostics;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 37 · un receptor que espera su reintento no debe detener a los demás. Primero la CARACTERIZACIÓN de lo que no
/// puede cambiar: cada receptor recibe las hormonas en el orden en que se publicaron, aunque sean de tipos distintos.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class FilaPorReceptorTests
{
    private static async Task Callado(Func<Task> accion)
    {
        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try { await accion(); }
        finally { Console.SetOut(original); }
    }

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Cada_receptor_recibe_en_el_orden_de_publicacion()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var a = new List<int>();
        var b = new List<int>();
        bus.Suscribir<PedidoCreado>("A", (e, _) => { a.Add(e.PedidoId); return Task.CompletedTask; });
        bus.Suscribir<PedidoEnviado>("A", (e, _) => { a.Add(-e.PedidoId); return Task.CompletedTask; });
        bus.Suscribir<PedidoCreado>("B", (e, _) => { b.Add(e.PedidoId); return Task.CompletedTask; });

        for (var i = 1; i <= 50; i++)
        {
            await bus.PublicarAsync(new PedidoCreado(i, 6, i));
            await bus.PublicarAsync(new PedidoEnviado(i, 6, [(1, 1)]));
        }
        await bus.EsperarInactivoAsync();

        Assert.Equal(Enumerable.Range(1, 50).SelectMany(i => new[] { i, -i }), a);
        Assert.Equal(Enumerable.Range(1, 50), b);
    }

    [Fact] // Un reintento no cambia el orden de ESE receptor: el 2 no se adelanta al 1 que se reintenta
    public async Task Un_reintento_no_cambia_el_orden_de_su_receptor()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(20)));
        var orden = new List<int>();
        var fallo = false;
        bus.Suscribir<PedidoCreado>("Facturación", (e, _) =>
        {
            if (e.PedidoId == 1 && !fallo) { fallo = true; throw new TimeoutException("lento"); }
            orden.Add(e.PedidoId);
            return Task.CompletedTask;
        });

        await Callado(async () =>
        {
            for (var i = 1; i <= 5; i++) await bus.PublicarAsync(new PedidoCreado(i, 6, i));
            await bus.EsperarInactivoAsync();
        });

        Assert.Equal([1, 2, 3, 4, 5], orden);
    }

    // ── Funciones de aptitud: el que reintenta se atrasa solo ─────────────────────────────

    [Fact] // Facturación espera 2 s antes de reintentar; Analítica no tiene por qué enterarse
    public async Task Un_receptor_que_espera_su_reintento_no_detiene_a_los_demas()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), new PoliticaDeReintentos(2, TimeSpan.FromSeconds(2)));
        var sanos = 0;
        var falloUnaVez = 0;
        var analiticaTermino = new TaskCompletionSource<TimeSpan>();
        var reloj = Stopwatch.StartNew();
        bus.Suscribir<PedidoCreado>("Facturación", (_, _) =>
            Interlocked.Exchange(ref falloUnaVez, 1) == 0 ? throw new TimeoutException("lento") : Task.CompletedTask);
        bus.Suscribir<PedidoCreado>("Analítica", (_, _) =>
        {
            if (Interlocked.Increment(ref sanos) == 10) analiticaTermino.TrySetResult(reloj.Elapsed);
            return Task.CompletedTask;
        });

        await Callado(async () =>
        {
            for (var i = 1; i <= 10; i++) await bus.PublicarAsync(new PedidoCreado(i, 6, i));
            var tardo = await analiticaTermino.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(tardo < TimeSpan.FromSeconds(1), $"Analítica esperó a Facturación: {tardo.TotalMilliseconds:0} ms");
            await bus.EsperarInactivoAsync(); // y al final, todo se entregó igual
        });

        Assert.Equal(10, sanos);
        Assert.Empty(bus.MensajesMuertos);
    }

    [Fact] // EsperarInactivo sigue significando «todos los receptores terminaron todo»
    public async Task EsperarInactivo_espera_a_la_fila_mas_lenta()
    {
        var bus = new BusEnMemoria();
        var lentos = 0;
        bus.Suscribir<PedidoCreado>("Lento", async (_, _) => { await Task.Delay(50); Interlocked.Increment(ref lentos); });
        bus.Suscribir<PedidoCreado>("Rápido", (_, _) => Task.CompletedTask);

        for (var i = 1; i <= 5; i++) await bus.PublicarAsync(new PedidoCreado(i, 6, i));
        await bus.EsperarInactivoAsync();

        Assert.Equal(5, lentos);
    }
}
