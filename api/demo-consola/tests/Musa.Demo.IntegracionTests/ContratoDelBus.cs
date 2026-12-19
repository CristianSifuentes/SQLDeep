using Musa.Demo.Mensajeria;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Escena 30 · el CONTRATO de IBusDeEventos, escrito una vez y corrido contra cada transporte. Si el bus en memoria y el
/// adaptador de RabbitMQ pasan las mismas pruebas, cambiar de uno a otro no cambia el comportamiento que ven los receptores.
/// (La forma de esperar y de contar los muertos es lo único que cada transporte aporta.)
/// </summary>
public abstract class ContratoDelBus
{
    protected static readonly PoliticaDeReintentos TresIntentos = new(3, TimeSpan.FromMilliseconds(1));

    protected abstract Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica);
    protected abstract Task<int> MuertosAsync(IBusDeEventos bus);

    protected async Task El_sobre_llega_entero()
    {
        var bus = await CrearAsync(new BandejaDeEntrada(), TresIntentos);
        PedidoCreado? creado = null;
        PedidoEnviado? enviado = null;
        bus.Suscribir<PedidoCreado>("Prueba", (e, _) => { creado = e; return Task.CompletedTask; });
        bus.Suscribir<PedidoEnviado>("Prueba", (e, _) => { enviado = e; return Task.CompletedTask; });
        var c = new PedidoCreado(901, 6, 64_000m, 12, "CLP");
        var v = new PedidoEnviado(901, 6, [(22, 2), (33, 1)], [(22, 2), (1004, 1)]);

        await bus.PublicarAsync(c);
        await bus.PublicarAsync(v);
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token);

        Assert.Equal((c.EventoId, 901, 6, 64_000m, (int?)12, "CLP"), (creado!.EventoId, creado.PedidoId, creado.ClienteId, creado.Total, creado.SubdivisionEnvioId, creado.Moneda));
        Assert.Equal(v.EventoId, enviado!.EventoId);
        Assert.Equal([(22, 2), (33, 1)], enviado.Lineas);
        Assert.Equal([(22, 2), (1004, 1)], enviado.Variantes!);
    }

    protected async Task Cada_receptor_recibe_su_copia()
    {
        var bus = await CrearAsync(new BandejaDeEntrada(), TresIntentos);
        int a = 0, b = 0;
        bus.Suscribir<PedidoCreado>("A", (_, _) => { Interlocked.Increment(ref a); return Task.CompletedTask; });
        bus.Suscribir<PedidoCreado>("B", (_, _) => { Interlocked.Increment(ref b); return Task.CompletedTask; });

        await bus.PublicarAsync(new PedidoCreado(902, 6, 10m));
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token);

        Assert.Equal((1, 1), (a, b));
    }

    protected async Task Un_duplicado_no_produce_un_segundo_efecto()
    {
        var bus = await CrearAsync(new BandejaDeEntrada(), TresIntentos);
        var efectos = 0;
        bus.Suscribir<PedidoCreado>("Inventario", (_, _) => { Interlocked.Increment(ref efectos); return Task.CompletedTask; });
        var evento = new PedidoCreado(903, 6, 10m);

        await bus.PublicarAsync(evento);
        await bus.PublicarAsync(evento);
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token);

        Assert.Equal(1, efectos);
    }

    protected async Task Lo_pasajero_se_reintenta_y_no_muere()
    {
        var bus = await CrearAsync(new BandejaDeEntrada(), TresIntentos);
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Facturación", (_, _) =>
            Interlocked.Increment(ref intentos) < 3 ? throw new TimeoutException("lento") : Task.CompletedTask);

        await bus.PublicarAsync(new PedidoCreado(904, 6, 10m));
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token);

        Assert.Equal(3, intentos);
        Assert.Equal(0, await MuertosAsync(bus));
    }

    protected async Task Lo_venenoso_muere_solo_para_su_receptor()
    {
        var bus = await CrearAsync(new BandejaDeEntrada(), TresIntentos);
        int intentos = 0, sanos = 0;
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) =>
        {
            Interlocked.Increment(ref intentos);
            throw new InvalidOperationException("el cliente 999 no existe");
        });
        bus.Suscribir<PedidoCreado>("Analítica", (_, _) => { Interlocked.Increment(ref sanos); return Task.CompletedTask; });

        await bus.PublicarAsync(new PedidoCreado(905, 999, 10m));
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token);

        Assert.Equal((3, 1), (intentos, sanos));
        Assert.Equal(1, await MuertosAsync(bus));
    }

    protected async Task Lo_permanente_muere_al_primer_intento()
    {
        var bus = await CrearAsync(new BandejaDeEntrada(),
                                   new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(1), PoliticaDeReintentos.FallaDeclaradaPermanente));
        var intentos = 0;
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) =>
        {
            Interlocked.Increment(ref intentos);
            throw new FallaPermanente("el cliente 999 no existe");
        });

        await bus.PublicarAsync(new PedidoCreado(906, 999, 10m));
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token);

        Assert.Equal(1, intentos);
        Assert.Equal(1, await MuertosAsync(bus));
    }
}
