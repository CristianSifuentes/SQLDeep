using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 34 · R19, lo que se sabe permanente no se reintenta. Primero la CARACTERIZACIÓN: con la política de la escena 28,
/// un PedidoCreado de un cliente inexistente se intenta 3 veces antes de morir. Se escribieron antes del cambio.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class FallasPermanentesTests
{
    private static readonly PoliticaDeReintentos TresRapidos = new(3, TimeSpan.FromMilliseconds(1));

    private static Notificaciones Notificaciones() =>
        new(new CatalogoEnMemoria(TimeSpan.Zero), [new NotificadorEmail(new EmailEnConsola())]);

    private static async Task Callado(Func<Task> accion)
    {
        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try { await accion(); }
        finally { Console.SetOut(original); }
    }

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Un_cliente_inexistente_hace_fallar_a_Notificaciones()
    {
        var falla = await Record.ExceptionAsync(() => Notificaciones().AlCrearseUnPedido(new PedidoCreado(901, 999, 10m), default));

        Assert.NotNull(falla);
    }

    [Fact] // Con la política de la escena 28 se gastan los 3 intentos
    public async Task Con_la_politica_de_la_escena_28_se_intenta_tres_veces()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), TresRapidos);
        var notificaciones = Notificaciones();
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Notificaciones", async (e, ct) => { intentos++; await notificaciones.AlCrearseUnPedido(e, ct); });

        await Callado(async () => { await bus.PublicarAsync(new PedidoCreado(901, 999, 10m)); await bus.EsperarInactivoAsync(); });

        Assert.Equal(3, intentos);
        Assert.Equal(3, Assert.Single(bus.MensajesMuertos).Intentos);
    }
}
