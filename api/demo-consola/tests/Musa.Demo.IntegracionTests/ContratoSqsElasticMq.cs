using Amazon.Runtime;
using Amazon.SQS;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Musa.Plataforma.Sqs;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Escena 41 · ElasticMQ: un emulador de SQS de código abierto, sin cuenta. No emula SNS, así que el bus corre en su modo
/// «sin SNS» (abanico por nombre de cola). Las credenciales son de relleno: ElasticMQ no las valida y no son secretos.
/// </summary>
public sealed class ElasticMqReal : IAsyncLifetime
{
    public IContainer Contenedor { get; } = new ContainerBuilder("softwaremill/elasticmq-native:latest")
        .WithPortBinding(9324, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(9324).ForPath("/?Action=ListQueues")))
        .Build();

    public IAmazonSQS Cliente() => new AmazonSQSClient(new BasicAWSCredentials("relleno", "relleno"), new AmazonSQSConfig
    {
        ServiceURL = $"http://{Contenedor.Hostname}:{Contenedor.GetMappedPublicPort(9324)}",
        AuthenticationRegion = "elasticmq",
    });

    public Task InitializeAsync() => Contenedor.StartAsync();
    public Task DisposeAsync() => Contenedor.DisposeAsync().AsTask();
}

/// <summary>El MISMO contrato del bus, contra ElasticMQ.</summary>
public sealed class ContratoSqsElasticMq(ElasticMqReal elasticMq) : ContratoDelBus, IClassFixture<ElasticMqReal>, IAsyncLifetime
{
    private readonly List<BusSqs> _buses = [];

    protected override async Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica)
    {
        var bus = await BusSqs.ConectarAsync(elasticMq.Cliente(), sns: null, bandeja, politica, prefijo: $"p{Guid.NewGuid():N}"[..12]);
        _buses.Add(bus);
        return bus;
    }

    protected override async Task<int> MuertosAsync(IBusDeEventos bus)
    {
        for (var i = 0; i < 50; i++)
        {
            var n = await ((BusSqs)bus).MuertosEnColaAsync();
            if (n > 0) return n;
            await Task.Delay(100);
        }
        return 0;
    }

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() { foreach (var b in _buses) await b.DisposeAsync(); }

    [FactConDocker] public Task Sobre() => El_sobre_llega_entero();
    [FactConDocker] public Task Abanico() => Cada_receptor_recibe_su_copia();
    [FactConDocker] public Task Duplicado() => Un_duplicado_no_produce_un_segundo_efecto();
    [FactConDocker] public Task Pasajero() => Lo_pasajero_se_reintenta_y_no_muere();
    [FactConDocker] public Task Venenoso() => Lo_venenoso_muere_solo_para_su_receptor();
    [FactConDocker] public Task Permanente() => Lo_permanente_muere_al_primer_intento();
}
