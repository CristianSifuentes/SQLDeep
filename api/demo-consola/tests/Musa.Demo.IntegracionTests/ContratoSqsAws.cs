using Musa.Plataforma.Sqs;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// AWS real puede costar: estas pruebas corren SOLO si las habilitas a propósito (MUSA_PRUEBAS_AWS=1) y hay credenciales en
/// la cadena estándar de AWS (perfil en ~/.aws o variables AWS_*). Nunca se escribe una clave en el repositorio.
/// </summary>
public sealed class FactConAwsAttribute : FactAttribute
{
    public FactConAwsAttribute()
    {
        var hayCredenciales = Environment.GetEnvironmentVariable("AWS_PROFILE") is not null
                              || Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID") is not null
                              || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aws", "credentials"));
        if (Environment.GetEnvironmentVariable("MUSA_PRUEBAS_AWS") != "1")
            Skip = "AWS real puede costar: habilítalo con MUSA_PRUEBAS_AWS=1 (y AWS_REGION).";
        else if (!hayCredenciales)
            Skip = "Sin credenciales de AWS (perfil en ~/.aws o variables AWS_*).";
    }
}

/// <summary>
/// Escena 41 · el MISMO contrato del bus contra AWS real (SQS + SNS). Cada prueba usa su propio prefijo y, al terminar,
/// borra todo lo que creó: suscripciones, tópico y colas.
/// </summary>
public sealed class ContratoSqsAws : ContratoDelBus, IAsyncLifetime
{
    private readonly List<BusSqs> _buses = [];

    protected override async Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica)
    {
        var (sqs, sns) = ClientesSqs.Desde("aws", null);
        var bus = await BusSqs.ConectarAsync(sqs, sns, bandeja, politica, prefijo: $"musa-prueba-{Guid.NewGuid():N}"[..24]);
        _buses.Add(bus);
        return bus;
    }

    protected override async Task<int> MuertosAsync(IBusDeEventos bus)
    {
        for (var i = 0; i < 100; i++) // en AWS los contadores de la cola son aproximados y tardan algo más
        {
            var n = await ((BusSqs)bus).MuertosEnColaAsync();
            if (n > 0) return n;
            await Task.Delay(200);
        }
        return 0;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var b in _buses)
        {
            await b.DisposeAsync();
            await b.BorrarRecursosAsync(); // nada queda en tu cuenta
        }
    }

    [FactConAws] public Task Sobre() => El_sobre_llega_entero();
    [FactConAws] public Task Abanico() => Cada_receptor_recibe_su_copia();
    [FactConAws] public Task Duplicado() => Un_duplicado_no_produce_un_segundo_efecto();
    [FactConAws] public Task Pasajero() => Lo_pasajero_se_reintenta_y_no_muere();
    [FactConAws] public Task Venenoso() => Lo_venenoso_muere_solo_para_su_receptor();
    [FactConAws] public Task Permanente() => Lo_permanente_muere_al_primer_intento();
}

/// <summary>Lo que sí se puede probar sin AWS: que la limpieza borra todas las colas del bus (contra ElasticMQ).</summary>
public sealed class LimpiezaSqsTests(ElasticMqReal elasticMq) : IClassFixture<ElasticMqReal>
{
    [FactConDocker]
    public async Task BorrarRecursos_no_deja_colas_del_bus()
    {
        var sqs = elasticMq.Cliente();
        var prefijo = $"p{Guid.NewGuid():N}"[..12];
        await using var bus = await BusSqs.ConectarAsync(sqs, sns: null, prefijo: prefijo);
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) => Task.CompletedTask);
        bus.Suscribir<PedidoEnviado>("Inventario", (_, _) => Task.CompletedTask);
        Assert.Equal(4, (await sqs.ListQueuesAsync(prefijo)).QueueUrls?.Count); // 2 colas + 2 de muertos

        await bus.DisposeAsync();
        await bus.BorrarRecursosAsync();

        Assert.Empty((await sqs.ListQueuesAsync(prefijo)).QueueUrls ?? []);
    }
}
