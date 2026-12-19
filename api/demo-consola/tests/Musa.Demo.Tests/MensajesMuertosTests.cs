using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 28 · R19 del lado de los RECEPTORES. Primero la CARACTERIZACIÓN: qué hace hoy el bus cuando un receptor falla.
/// Se escribieron antes del cambio: con la configuración de siempre, nada de esto debe moverse.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class MensajesMuertosTests
{
    private static async Task<string> Capturar(Func<Task> accion)
    {
        var original = Console.Out;
        var escritor = new StringWriter();
        Console.SetOut(escritor);
        try { await accion(); }
        finally { Console.SetOut(original); }
        return escritor.ToString();
    }

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact] // Un receptor que falla no tumba a los demás, ni al que publica, ni a las hormonas que siguen
    public async Task Un_receptor_que_falla_no_detiene_a_nadie()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var otros = new List<int>();
        bus.Suscribir<PedidoCreado>("Frágil", (_, _) => throw new InvalidOperationException("siempre"));
        bus.Suscribir<PedidoCreado>("Sano", (e, _) => { lock (otros) otros.Add(e.PedidoId); return Task.CompletedTask; });

        var salida = await Capturar(async () =>
        {
            await bus.PublicarAsync(new PedidoCreado(901, 6, 10m));
            await bus.PublicarAsync(new PedidoCreado(902, 6, 20m));
            await bus.EsperarInactivoAsync();
        });

        Assert.Equal([901, 902], otros);
        Assert.Equal(2, salida.Split("Frágil falló con PedidoCreado: siempre").Length - 1); // un intento por hormona
    }

    [Fact] // Escena 20: con bandeja de entrada, solo una NUEVA entrega del mismo evento lo reintenta
    public async Task Tres_entregas_de_un_evento_que_falla_una_vez_son_dos_intentos()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Frágil", (_, _) =>
            ++intentos == 1 ? throw new InvalidOperationException("caída momentánea") : Task.CompletedTask);
        var evento = new PedidoCreado(202, 6, 50m);

        await Capturar(async () =>
        {
            for (var i = 0; i < 3; i++) await bus.PublicarAsync(evento);
            await bus.EsperarInactivoAsync();
        });

        Assert.Equal(2, intentos);
    }
}
