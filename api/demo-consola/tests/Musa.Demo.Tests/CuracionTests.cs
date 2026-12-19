using Musa.Demo.Aplicacion;
using Musa.Demo.Curacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 22. Sin caracterización nueva: el módulo es nuevo, solo se suscribe al bus
/// y no escribe en consola, así que las salidas y las 98 pruebas anteriores no cambian.
/// </summary>
public class CuracionTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Mas_vendidos_suma_unidades_por_producto()
    {
        var t = new Tendencias();
        await t.AlEnviarseUnPedido(new PedidoEnviado(1, 8, [(22, 3), (36, 1)]), default);
        await t.AlEnviarseUnPedido(new PedidoEnviado(2, 6, [(22, 2), (2, 1)]), default);

        Assert.Equal([(22, 5), (2, 1), (36, 1)], t.MasVendidos(3));
    }

    [Fact] // Con el bus y su bandeja de entrada, un envío duplicado no infla el ranking
    public async Task Un_envio_duplicado_no_infla_el_ranking()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var t = new Tendencias();
        bus.Suscribir<PedidoEnviado>("Curación", t.AlEnviarseUnPedido);
        var envio = new PedidoEnviado(1, 8, [(22, 3)]);

        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            await bus.PublicarAsync(envio);
            await bus.PublicarAsync(envio);
            await bus.EsperarInactivoAsync();
        }
        finally { Console.SetOut(original); }

        Assert.Equal([(22, 3)], t.MasVendidos(1));
    }

    [Fact] // La proyección es desechable: reconstruida desde los pedidos, da lo mismo que en vivo
    public async Task Reconstruir_desde_los_pedidos_da_lo_mismo_que_en_vivo()
    {
        var catalogo = new CatalogoEnMemoria(TimeSpan.Zero);
        var repo = new PedidosEnMemoria();
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var enVivo = new Tendencias();
        bus.Suscribir<PedidoEnviado>("Curación", enVivo.AlEnviarseUnPedido);
        var servicio = new ServicioPedidos(catalogo, new VariantesEnMemoria(catalogo), repo,
            new CalculadoraDescuentos([new DescuentoRegular()]), bus, new GeografiaEnMemoria(), TimeProvider.System);

        foreach (var lineas in new IReadOnlyList<(int, int)>[] { [(22, 3), (36, 1)], [(22, 2), (2, 1)], [(36, 2)] })
            await servicio.EnviarAsync((await servicio.CrearAsync(new SolicitudPedido(8, 4, 4, lineas))).Valor!.PedidoId);
        await servicio.CrearAsync(new SolicitudPedido(8, 4, 4, [(1, 9)])); // creado pero NO enviado: no cuenta
        await bus.EsperarInactivoAsync();

        Assert.Equal(enVivo.MasVendidos(10), Tendencias.Reconstruir(repo.Todos()).MasVendidos(10));
        Assert.DoesNotContain(enVivo.MasVendidos(10), t => t.ProductoId == 1);
    }

    [Fact] // Una exposición tiene fechas
    public void Una_coleccion_solo_es_vigente_entre_sus_fechas()
    {
        var c = new Coleccion(1, "Invierno", "Equipo Musa", Hoy.AddDays(-1), Hoy.AddDays(1), [33]);

        Assert.True(c.VigenteEn(Hoy));
        Assert.False(c.VigenteEn(Hoy.AddDays(2)));
        Assert.False(c.VigenteEn(Hoy.AddDays(-2)));
    }

    [Fact] // Solo IDs: un producto que ya no existe se omite, sin romperse
    public async Task Una_coleccion_omite_productos_que_ya_no_existen()
    {
        var c = new Coleccion(1, "Paisajes", "Equipo Musa", Hoy, Hoy.AddDays(30), [1, 15, 999]);

        var visibles = c.Visibles(await new CatalogoEnMemoria(TimeSpan.Zero).ProductosAsync());

        Assert.Equal([1, 15], visibles.Select(p => p.ProductoId));
    }

    [Fact] // Lo pagado se etiqueta siempre
    public void Lo_patrocinado_se_etiqueta()
    {
        Assert.EndsWith("PATROCINADA", new Coleccion(3, "Galería de la semana", "Galería", Hoy, Hoy.AddDays(7), [33], Patrocinada: true).Etiqueta);
        Assert.Equal("Paisajes", new Coleccion(1, "Paisajes", "Equipo Musa", Hoy, Hoy.AddDays(7), [1]).Etiqueta);
    }

    [Fact] // Arquitectura: el módulo Curación solo lee. No depende de nada que escriba ni de la consola.
    public void El_modulo_curacion_no_depende_de_nada_que_escriba()
    {
        Type[] prohibidos = [typeof(ServicioPedidos), typeof(ServicioEjemplares), typeof(IRepositorioPedidos),
                             typeof(IBusDeEventos), typeof(IRegistroReservas), typeof(Ui), typeof(Console)];
        var curacion = typeof(Tendencias).Assembly.GetTypes().Where(t => t.Namespace == typeof(Tendencias).Namespace);

        var violaciones = (from tipo in curacion
                           from usado in NucleoLimpioTests.Referencias(tipo)
                           where prohibidos.Contains(usado)
                           select $"{NucleoLimpioTests.RaizDe(tipo).Name} → {usado.Name}").Distinct().ToList();

        Assert.True(violaciones.Count == 0, "Curación depende de:\n" + string.Join("\n", violaciones));
    }
}
