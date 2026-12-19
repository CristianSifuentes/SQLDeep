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

    // ── Funciones de aptitud de R19: nada se pierde en silencio, nada se procesa dos veces ──

    private static readonly PoliticaDeReintentos TresRapidos = new(3, TimeSpan.FromMilliseconds(1));

    [Fact] // Una falla pasajera se resuelve sola, sin que nadie la vea
    public async Task Una_falla_pasajera_se_reintenta_y_no_queda_muerta()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), TresRapidos);
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Frágil", (_, _) =>
            ++intentos < 3 ? throw new TimeoutException("lento") : Task.CompletedTask);

        await Capturar(async () => { await bus.PublicarAsync(new PedidoCreado(901, 6, 10m)); await bus.EsperarInactivoAsync(); });

        Assert.Equal(3, intentos);
        Assert.Empty(bus.MensajesMuertos);
    }

    [Fact] // Un mensaje venenoso: se rinde tras la política y queda POR RECEPTOR; los demás ya lo procesaron
    public async Task Un_mensaje_venenoso_queda_muerto_solo_para_su_receptor()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), TresRapidos);
        var intentos = 0;
        var sanos = 0;
        bus.Suscribir<PedidoCreado>("Notificaciones", (e, _) =>
        {
            intentos++;
            return e.ClienteId == 999 ? throw new InvalidOperationException("el cliente 999 no existe") : Task.CompletedTask;
        });
        bus.Suscribir<PedidoCreado>("Analítica", (_, _) => { sanos++; return Task.CompletedTask; });
        var venenoso = new PedidoCreado(901, 999, 10m);

        await Capturar(async () =>
        {
            await bus.PublicarAsync(venenoso);
            await bus.PublicarAsync(new PedidoCreado(902, 6, 20m)); // el que sigue pasa
            await bus.EsperarInactivoAsync();
        });

        var muerto = Assert.Single(bus.MensajesMuertos);
        Assert.Equal(("Notificaciones", 3, "el cliente 999 no existe"), (muerto.Receptor, muerto.Intentos, muerto.Motivo));
        Assert.Same(venenoso, muerto.Evento);
        Assert.Equal(4, intentos); // 3 del venenoso + 1 del sano
        Assert.Equal(2, sanos);
    }

    [Fact] // Una persona arregla la causa y reintenta: se procesa una vez, solo en ese receptor
    public async Task Reintentar_un_muerto_lo_procesa_una_vez_y_solo_en_su_receptor()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), TresRapidos);
        var caido = true;
        var efectos = 0;
        var otros = 0;
        bus.Suscribir<PedidoCreado>("Facturación", (_, _) =>
        {
            if (caido) throw new InvalidOperationException("servicio de facturas caído");
            efectos++;
            return Task.CompletedTask;
        });
        bus.Suscribir<PedidoCreado>("Analítica", (_, _) => { otros++; return Task.CompletedTask; });

        await Capturar(async () =>
        {
            await bus.PublicarAsync(new PedidoCreado(901, 6, 10m));
            await bus.EsperarInactivoAsync();
            caido = false;
            var muerto = Assert.Single(bus.MensajesMuertos);
            Assert.True(await bus.ReintentarAsync(muerto));
            Assert.False(await bus.ReintentarAsync(muerto)); // ya no está en la cola
        });

        Assert.Equal((1, 1), (efectos, otros));
        Assert.Empty(bus.MensajesMuertos);
    }

    [Fact] // Si una entrega posterior del mismo evento lo logra, deja de estar muerto
    public async Task Una_reentrega_exitosa_lo_saca_de_los_muertos()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Frágil", (_, _) =>
            ++intentos == 1 ? throw new InvalidOperationException("caída momentánea") : Task.CompletedTask);
        var evento = new PedidoCreado(202, 6, 50m);

        await Capturar(async () =>
        {
            await bus.PublicarAsync(evento);
            await bus.EsperarInactivoAsync();
            Assert.Single(bus.MensajesMuertos);
            await bus.PublicarAsync(evento);
            await bus.EsperarInactivoAsync();
        });

        Assert.Empty(bus.MensajesMuertos);
    }
}
