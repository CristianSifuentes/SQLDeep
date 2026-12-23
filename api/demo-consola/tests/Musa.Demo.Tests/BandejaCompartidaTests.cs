using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 35 · la bandeja de entrada compartida. Primero la CARACTERIZACIÓN del problema que dejó escrito la escena 32:
/// dos instancias de un receptor, cada una con su bandeja en memoria, no ven los duplicados de la otra.
/// (Dos buses en memoria hacen de dos procesos: es determinista y no necesita broker.)
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class BandejaCompartidaTests
{
    private static async Task<int> DosInstancias(BandejaDeEntrada bandejaA, BandejaDeEntrada bandejaB)
    {
        var efectos = 0;
        var a = new BusEnMemoria(bandejaA);
        var b = new BusEnMemoria(bandejaB);
        a.Suscribir<PedidoCreado>("Notificaciones", (_, _) => { Interlocked.Increment(ref efectos); return Task.CompletedTask; });
        b.Suscribir<PedidoCreado>("Notificaciones", (_, _) => { Interlocked.Increment(ref efectos); return Task.CompletedTask; });
        var evento = new PedidoCreado(951, 8, 120m);

        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            await a.PublicarAsync(evento); // el broker se lo entrega a una instancia…
            await b.PublicarAsync(evento); // …y el duplicado, a la otra
            await a.EsperarInactivoAsync();
            await b.EsperarInactivoAsync();
        }
        finally { Console.SetOut(original); }
        return efectos;
    }

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Con_una_bandeja_por_instancia_el_duplicado_produce_dos_efectos() =>
        Assert.Equal(2, await DosInstancias(new BandejaDeEntrada(), new BandejaDeEntrada()));

    // ── Funciones de aptitud: una sola bandeja para todas las instancias ──────────────────

    [Fact] // La misma idea que la tabla compartida, en memoria: si las dos preguntan al mismo árbitro, un solo efecto
    public async Task Con_una_bandeja_compartida_el_duplicado_produce_un_efecto()
    {
        var compartida = new BandejaDeEntrada();
        Assert.Equal(1, await DosInstancias(compartida, compartida));
    }
}
