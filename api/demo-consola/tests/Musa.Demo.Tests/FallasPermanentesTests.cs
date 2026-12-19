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

    // ── Funciones de aptitud: lo permanente no gasta reintentos; lo pasajero sí los usa ──

    private static readonly PoliticaDeReintentos ConCriterio = new(3, TimeSpan.FromMilliseconds(1), PoliticaDeReintentos.FallaDeclaradaPermanente);

    [Fact]
    public async Task Notificaciones_dice_que_un_cliente_inexistente_es_permanente()
    {
        var falla = await Assert.ThrowsAsync<FallaPermanente>(() => Notificaciones().AlCrearseUnPedido(new PedidoCreado(901, 999, 10m), default));

        Assert.Equal("el cliente 999 no existe", falla.Message);
    }

    [Fact] // El caso que dejó pendiente la escena 28
    public async Task Con_criterio_lo_permanente_muere_al_primer_intento()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), ConCriterio);
        var notificaciones = Notificaciones();
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Notificaciones", async (e, ct) => { intentos++; await notificaciones.AlCrearseUnPedido(e, ct); });

        await Callado(async () => { await bus.PublicarAsync(new PedidoCreado(901, 999, 10m)); await bus.EsperarInactivoAsync(); });

        Assert.Equal(1, intentos);
        var muerto = Assert.Single(bus.MensajesMuertos);
        Assert.Equal((1, "el cliente 999 no existe"), (muerto.Intentos, muerto.Motivo));
    }

    [Fact] // El criterio no vuelve permanente lo pasajero
    public async Task Con_criterio_lo_pasajero_se_sigue_reintentando()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada(), ConCriterio);
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Facturación", (_, _) => ++intentos < 3 ? throw new TimeoutException("lento") : Task.CompletedTask);

        await Callado(async () => { await bus.PublicarAsync(new PedidoCreado(902, 8, 10m)); await bus.EsperarInactivoAsync(); });

        Assert.Equal(3, intentos);
        Assert.Empty(bus.MensajesMuertos);
    }

    [Theory] // La regla, sola
    [InlineData(1, false, true)]
    [InlineData(2, false, true)]
    [InlineData(3, false, false)]
    [InlineData(1, true, false)]
    public void Reintenta_solo_lo_pasajero_y_dentro_del_tope(int intento, bool permanente, bool esperado)
    {
        Exception ex = permanente ? new FallaPermanente("no") : new TimeoutException("lento");

        Assert.Equal(esperado, ConCriterio.Reintenta(ex, intento));
    }
}
