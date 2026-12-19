using Musa.Plataforma.ServiceBus;

namespace Musa.Demo.IntegracionTests;

/// <summary>Escena 40 · el MISMO contrato del bus, ahora contra el emulador de Azure Service Bus. Cada prueba usa su propio tópico.</summary>
public sealed class ContratoServiceBus(ServiceBusEmulador emulador) : ContratoDelBus, IClassFixture<ServiceBusEmulador>, IAsyncLifetime
{
    private readonly List<BusServiceBus> _buses = [];

    protected override async Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica)
    {
        var bus = await BusServiceBus.ConectarAsync(emulador.Conexion, emulador.ConexionAdministracion, bandeja, politica,
                                                    prefijo: $"p{Guid.NewGuid():N}"[..12]);
        _buses.Add(bus);
        return bus;
    }

    protected override async Task<int> MuertosAsync(IBusDeEventos bus)
    {
        for (var i = 0; i < 50; i++) // mover a muertos ocurre en el servicio justo después del último intento
        {
            var n = await ((BusServiceBus)bus).MuertosEnColaAsync();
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
