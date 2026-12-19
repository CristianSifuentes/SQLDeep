using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 20 (R18): recibir dos veces el mismo evento no cambia nada.
/// Se compara el bus SIN bandeja (el problema) contra el bus CON bandeja (la solución), con los receptores reales.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class IdempotenciaTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);

    private static async Task<(int Stock, int Pedidos)> EntregarDosVeces(BandejaDeEntrada? bandeja)
    {
        var bus = new BusEnMemoria(bandeja);
        var inventario = new Inventario(new VariantesEnMemoria(Catalogo));
        var analitica = new AnaliticaVentas(Catalogo, new GeografiaEnMemoria(), [new AgruparPorSubdivision(), new AgruparPorPais()]);
        bus.Suscribir<PedidoEnviado>("Inventario", inventario.AlEnviarseUnPedido);
        bus.Suscribir<PedidoCreado>("Analítica", analitica.AlCrearseUnPedido);

        var creado = new PedidoCreado(201, 6, 873.97m);
        var enviado = new PedidoEnviado(201, 6, [(2, 2)], [(2, 2)]);
        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            foreach (var _ in new[] { 1, 2 }) // "al menos una vez": el mismo hecho, entregado dos veces
            {
                await bus.PublicarAsync(creado);
                await bus.PublicarAsync(enviado);
            }
            await bus.EsperarInactivoAsync();
        }
        finally { Console.SetOut(original); }

        return (await inventario.StockDeAsync(2), analitica.Resumen().Sum(r => r.Pedidos));
    }

    [Fact] // El problema, fijado: sin bandeja, un duplicado produce dos efectos
    public async Task Sin_bandeja_un_duplicado_descuenta_y_cuenta_dos_veces()
    {
        var (stock, pedidos) = await EntregarDosVeces(null);

        Assert.Equal(18 - 4, stock);
        Assert.Equal(2, pedidos);
    }

    [Fact] // La solución: con bandeja, el estado final es el de una sola entrega
    public async Task Con_bandeja_un_duplicado_no_cambia_nada()
    {
        var (stock, pedidos) = await EntregarDosVeces(new BandejaDeEntrada());

        Assert.Equal(18 - 2, stock);
        Assert.Equal(1, pedidos);
    }

    [Fact] // Identidad, no contenido: dos pedidos iguales son dos hechos distintos
    public void Dos_hechos_con_el_mismo_contenido_no_son_duplicados()
    {
        var bandeja = new BandejaDeEntrada();
        var a = new PedidoCreado(201, 6, 100m);
        var b = new PedidoCreado(201, 6, 100m);

        Assert.NotEqual(a.EventoId, b.EventoId);
        Assert.True(bandeja.PrimeraVez("Lealtad", a.EventoId));
        Assert.True(bandeja.PrimeraVez("Lealtad", b.EventoId));
    }

    [Fact] // La bandeja es por receptor: que Lealtad ya lo procesó no le impide a Inventario procesarlo
    public void Cada_receptor_tiene_su_propia_memoria()
    {
        var bandeja = new BandejaDeEntrada();
        var id = Guid.NewGuid();

        Assert.True(bandeja.PrimeraVez("Lealtad", id));
        Assert.True(bandeja.PrimeraVez("Inventario", id));
        Assert.False(bandeja.PrimeraVez("Lealtad", id));
    }

    [Fact] // Atómica: de 100 entregas simultáneas del mismo evento, procesa una
    public async Task Entregas_simultaneas_del_mismo_evento_procesan_una()
    {
        var bandeja = new BandejaDeEntrada();
        var id = Guid.NewGuid();

        var resultados = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() => bandeja.PrimeraVez("Lealtad", id))));

        Assert.Equal(1, resultados.Count(r => r));
    }

    [Fact] // Si el receptor falla, la bandeja lo olvida: la siguiente entrega lo reintenta y esta vez sí cuenta
    public async Task Un_receptor_que_falla_puede_reintentar()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var intentos = 0;
        var exitos = 0;
        bus.Suscribir<PedidoCreado>("Frágil", (_, _) =>
        {
            if (++intentos == 1) throw new InvalidOperationException("caída momentánea");
            exitos++;
            return Task.CompletedTask;
        });

        var evento = new PedidoCreado(201, 6, 100m);
        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            await bus.PublicarAsync(evento);
            await bus.PublicarAsync(evento);
            await bus.PublicarAsync(evento);
            await bus.EsperarInactivoAsync();
        }
        finally { Console.SetOut(original); }

        Assert.Equal(2, intentos); // falló, reintentó y luego ignoró el tercer duplicado
        Assert.Equal(1, exitos);
    }
}
