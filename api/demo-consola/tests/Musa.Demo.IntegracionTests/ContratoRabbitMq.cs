using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Testcontainers.RabbitMq;

namespace Musa.Demo.IntegracionTests;

/// <summary>Se salta (no falla) si no hay Docker: las pruebas de siempre no deben depender de él.</summary>
public sealed class FactConDockerAttribute : FactAttribute
{
    public FactConDockerAttribute()
    {
        string[] sockets = ["/var/run/docker.sock", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".docker/run/docker.sock")];
        if (Environment.GetEnvironmentVariable("DOCKER_HOST") is null && !sockets.Any(File.Exists))
            Skip = "Sin Docker: el contrato contra RabbitMQ no se corre aquí.";
    }
}

/// <summary>Un RabbitMQ real en un contenedor, uno para toda la clase. Testcontainers lo levanta y lo destruye.</summary>
public sealed class RabbitMqReal : IAsyncLifetime
{
    public RabbitMqContainer Contenedor { get; } = new RabbitMqBuilder("rabbitmq:4-management").Build();
    public Task InitializeAsync() => Contenedor.StartAsync();
    public Task DisposeAsync() => Contenedor.DisposeAsync().AsTask();
}

/// <summary>El MISMO contrato, contra RabbitMQ. Cada prueba usa su propio prefijo de colas para no pisarse.</summary>
public sealed class ContratoRabbitMq(RabbitMqReal rabbit) : ContratoDelBus, IClassFixture<RabbitMqReal>, IAsyncLifetime
{
    private readonly List<BusRabbitMq> _buses = [];

    protected override async Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica)
    {
        var bus = await BusRabbitMq.ConectarAsync(new Uri(rabbit.Contenedor.GetConnectionString()), bandeja, politica,
                                                  prefijo: $"prueba-{Guid.NewGuid():N}");
        _buses.Add(bus);
        return bus;
    }

    protected override async Task<int> MuertosAsync(IBusDeEventos bus)
    {
        // El dead-lettering ocurre en el broker justo después del último nack: se le da un momento.
        var rabbitBus = (BusRabbitMq)bus;
        for (var i = 0; i < 50; i++)
        {
            var n = await rabbitBus.MuertosEnColaAsync();
            if (n > 0) return (int)n;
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
