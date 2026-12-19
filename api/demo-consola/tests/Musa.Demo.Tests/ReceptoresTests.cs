using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Caracterización de los receptores de PedidoCreado, escrita ANTES de la escena 16 (Dinero con moneda).
/// Fija lo que hoy ven el cliente (aviso), Lealtad (puntos) y Analítica (totales) con un evento SIN moneda.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class ReceptoresTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    private static readonly PedidoCreado DeLaEscena8 = new(201, 6, 873.97m);

    [Fact]
    public async Task El_aviso_al_cliente_dice_lo_mismo_que_en_la_escena_8()
    {
        var pasarela = new Pasarela();
        var notificaciones = new Notificaciones(Catalogo, [new NotificadorEmail(pasarela)]);

        await notificaciones.AlCrearseUnPedido(DeLaEscena8, default);

        Assert.Equal("Hola Agustina, recibimos tu pedido #201 por $873.97. — Musa, arte en línea", Assert.Single(pasarela.Textos));
    }

    [Fact]
    public async Task Lealtad_da_un_punto_por_cada_100()
    {
        var salida = await Capturar(() => new ProgramaLealtad().AlCrearseUnPedido(DeLaEscena8, default));

        Assert.Contains("Lealtad ← PedidoCreado #201: +8 puntos al cliente 6 (total 8)", salida);
    }

    [Fact]
    public async Task Analitica_suma_por_ubicacion()
    {
        var analitica = new AnaliticaVentas(Catalogo, new GeografiaEnMemoria(), [new AgruparPorSubdivision(), new AgruparPorPais()]);

        await Capturar(async () =>
        {
            await analitica.AlCrearseUnPedido(new PedidoCreado(201, 6, 873.97m), default);
            await analitica.AlCrearseUnPedido(new PedidoCreado(202, 6, 100m), default);
        });

        var (ubicacion, pedidos, total) = Assert.Single(analitica.Resumen());
        Assert.Equal("CL · Chile (todo el país)", ubicacion);
        Assert.Equal(2, pedidos);
        Assert.Equal(Dinero.EnBase(973.97m), total); // escena 16: el mismo 973.97, ahora con su moneda
    }

    private sealed class Pasarela : IPasarelaEmail
    {
        public List<string> Textos { get; } = [];
        public void Enviar(int clienteId, string texto) => Textos.Add(texto);
    }

    private static async Task<string> Capturar(Func<Task> accion)
    {
        var original = Console.Out;
        var buffer = new StringWriter();
        Console.SetOut(buffer);
        try { await accion(); }
        finally { Console.SetOut(original); }
        return buffer.ToString();
    }
}
