using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Musa.Plataforma.Sqs;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Se salta si no hay Docker o si no está LOCALSTACK_AUTH_TOKEN en el entorno: LocalStack exige una cuenta para arrancar.
/// El token es TUYO: se lee del entorno y se le pasa al contenedor, nunca se escribe ni se imprime.
/// </summary>
public sealed class FactConLocalStackAttribute : FactAttribute
{
    public FactConLocalStackAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LOCALSTACK_AUTH_TOKEN")))
            Skip = "Sin LOCALSTACK_AUTH_TOKEN: LocalStack exige una cuenta (export LOCALSTACK_AUTH_TOKEN=… en tu terminal).";
        else if (new FactConDockerAttribute().Skip is { } sinDocker)
            Skip = sinDocker;
    }
}

/// <summary>Escena 41 · LocalStack: SNS + SQS como en AWS, en tu máquina. Solo se levanta si hay token (si no, ni se descarga).</summary>
public sealed class LocalStackReal : IAsyncLifetime
{
    private IContainer? _contenedor;

    public string Url => $"http://{_contenedor!.Hostname}:{_contenedor.GetMappedPublicPort(4566)}";

    public async Task InitializeAsync()
    {
        var token = Environment.GetEnvironmentVariable("LOCALSTACK_AUTH_TOKEN");
        if (string.IsNullOrWhiteSpace(token)) return; // las pruebas se saltan: no se descarga nada
        _contenedor = new ContainerBuilder("localstack/localstack:latest")
            .WithEnvironment("LOCALSTACK_AUTH_TOKEN", token)
            .WithEnvironment("SERVICES", "sqs,sns")
            .WithPortBinding(4566, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(4566).ForPath("/_localstack/health")))
            .Build();
        await _contenedor.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_contenedor is not null) await _contenedor.DisposeAsync();
    }
}

/// <summary>El MISMO contrato del bus, contra LocalStack, con SNS para el abanico.</summary>
public sealed class ContratoSqsLocalStack(LocalStackReal localStack) : ContratoDelBus, IClassFixture<LocalStackReal>, IAsyncLifetime
{
    private readonly List<BusSqs> _buses = [];

    protected override async Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica)
    {
        var (sqs, sns) = ClientesSqs.Desde(localStack.Url, localStack.Url);
        var bus = await BusSqs.ConectarAsync(sqs, sns, bandeja, politica, prefijo: $"p{Guid.NewGuid():N}"[..12]);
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

    [FactConLocalStack] public Task Sobre() => El_sobre_llega_entero();
    [FactConLocalStack] public Task Abanico() => Cada_receptor_recibe_su_copia();
    [FactConLocalStack] public Task Duplicado() => Un_duplicado_no_produce_un_segundo_efecto();
    [FactConLocalStack] public Task Pasajero() => Lo_pasajero_se_reintenta_y_no_muere();
    [FactConLocalStack] public Task Venenoso() => Lo_venenoso_muere_solo_para_su_receptor();
    [FactConLocalStack] public Task Permanente() => Lo_permanente_muere_al_primer_intento();
}
