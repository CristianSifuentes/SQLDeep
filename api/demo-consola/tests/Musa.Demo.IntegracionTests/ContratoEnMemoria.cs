using Musa.Demo.Mensajeria;

namespace Musa.Demo.IntegracionTests;

/// <summary>El contrato contra el bus en memoria: corre siempre, sin Docker. Es la referencia.</summary>
public sealed class ContratoEnMemoria : ContratoDelBus
{
    protected override Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica) =>
        Task.FromResult<IBusDeEventos>(new BusEnMemoria(bandeja, politica));

    protected override Task<int> MuertosAsync(IBusDeEventos bus) => Task.FromResult(((BusEnMemoria)bus).MensajesMuertos.Count);

    [Fact] public Task Sobre() => El_sobre_llega_entero();
    [Fact] public Task Abanico() => Cada_receptor_recibe_su_copia();
    [Fact] public Task Duplicado() => Un_duplicado_no_produce_un_segundo_efecto();
    [Fact] public Task Pasajero() => Lo_pasajero_se_reintenta_y_no_muere();
    [Fact] public Task Venenoso() => Lo_venenoso_muere_solo_para_su_receptor();
    [Fact] public Task Permanente() => Lo_permanente_muere_al_primer_intento();
}
