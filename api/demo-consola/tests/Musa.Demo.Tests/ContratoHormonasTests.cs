using System.Text.Json;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 33 · DC25, el contrato explícito de las hormonas. Primero la CARACTERIZACIÓN: los mensajes que el adaptador de
/// RabbitMQ publicaba (v0, grabados) y cómo los lee hoy el consumidor. Se escribieron antes del cambio.
/// </summary>
public class ContratoHormonasTests
{
    private static readonly JsonSerializerOptions ComoEnLaEscena30 = new() { IncludeFields = true };

    // ── Caracterización: v0, tal como viaja hoy ────────────────────────────────────────

    [Fact]
    public void PedidoCreado_v0_se_lee_con_el_serializador_de_hoy()
    {
        var e = JsonSerializer.Deserialize<PedidoCreado>(ContratosGrabados.Leer("hormona-PedidoCreado.v0.json"), ComoEnLaEscena30)!;

        Assert.Equal((Guid.Parse("0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c01"), 951, 8, 64000m, (int?)12, "CLP"),
                     (e.EventoId, e.PedidoId, e.ClienteId, e.Total, e.SubdivisionEnvioId, e.Moneda));
    }

    [Fact]
    public void PedidoEnviado_v0_viaja_con_Item1_e_Item2()
    {
        var crudo = ContratosGrabados.Leer("hormona-PedidoEnviado.v0.json");
        var e = JsonSerializer.Deserialize<PedidoEnviado>(crudo, ComoEnLaEscena30)!;

        Assert.Contains("\"Item1\"", crudo);
        Assert.Equal([(22, 2), (33, 1)], e.Lineas);
        Assert.Equal([(22, 2), (1004, 1)], e.Variantes!);
    }

    [Fact]
    public void SubPedidoEnviado_v0_se_lee_con_el_serializador_de_hoy()
    {
        var e = JsonSerializer.Deserialize<SubPedidoEnviado>(ContratosGrabados.Leer("hormona-SubPedidoEnviado.v0.json"), ComoEnLaEscena30)!;

        Assert.Equal((951, 8, 2), (e.PedidoId, e.ClienteId, e.VendedorId));
        Assert.Equal([(1004, 1)], e.Variantes);
    }
}
