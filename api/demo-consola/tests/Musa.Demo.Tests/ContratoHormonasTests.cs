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
        var e = JsonSerializer.Deserialize<PedidoCreado>(Grabaciones.Leer("hormona-PedidoCreado.v0.json"), ComoEnLaEscena30)!;

        Assert.Equal((Guid.Parse("0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c01"), 951, 8, 64000m, (int?)12, "CLP"),
                     (e.EventoId, e.PedidoId, e.ClienteId, e.Total, e.SubdivisionEnvioId, e.Moneda));
    }

    [Fact]
    public void PedidoEnviado_v0_viaja_con_Item1_e_Item2()
    {
        var crudo = Grabaciones.Leer("hormona-PedidoEnviado.v0.json");
        var e = JsonSerializer.Deserialize<PedidoEnviado>(crudo, ComoEnLaEscena30)!;

        Assert.Contains("\"Item1\"", crudo);
        Assert.Equal([(22, 2), (33, 1)], e.Lineas);
        Assert.Equal([(22, 2), (1004, 1)], e.Variantes!);
    }

    [Fact]
    public void SubPedidoEnviado_v0_se_lee_con_el_serializador_de_hoy()
    {
        var e = JsonSerializer.Deserialize<SubPedidoEnviado>(Grabaciones.Leer("hormona-SubPedidoEnviado.v0.json"), ComoEnLaEscena30)!;

        Assert.Equal((951, 8, 2), (e.PedidoId, e.ClienteId, e.VendedorId));
        Assert.Equal([(1004, 1)], e.Variantes);
    }

    // ── Funciones de aptitud de DC25: v1 explícito, v0 se sigue entendiendo ──────────────

    private static byte[] Grabado(string archivo) => System.Text.Encoding.UTF8.GetBytes(Grabaciones.Leer(archivo));
    private static readonly Guid Id1 = Guid.Parse("0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c01");
    private static readonly Guid Id2 = Guid.Parse("0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c02");
    private static readonly Guid Id3 = Guid.Parse("0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c03");

    [Theory] // Un mensaje viejo que siga en la cola se entiende igual que uno nuevo
    [InlineData("v0")]
    [InlineData("v1")]
    public void Las_dos_versiones_se_leen_igual(string version)
    {
        var c = (PedidoCreado)ContratoHormonas.Leer(typeof(PedidoCreado), Grabado($"hormona-PedidoCreado.{version}.json"));
        var e = (PedidoEnviado)ContratoHormonas.Leer(typeof(PedidoEnviado), Grabado($"hormona-PedidoEnviado.{version}.json"));
        var s = (SubPedidoEnviado)ContratoHormonas.Leer(typeof(SubPedidoEnviado), Grabado($"hormona-SubPedidoEnviado.{version}.json"));

        Assert.Equal((Id1, 951, 8, 64000m, (int?)12, "CLP"), (c.EventoId, c.PedidoId, c.ClienteId, c.Total, c.SubdivisionEnvioId, c.Moneda));
        Assert.Equal(Id2, e.EventoId);
        Assert.Equal([(22, 2), (33, 1)], e.Lineas);
        Assert.Equal([(22, 2), (1004, 1)], e.Variantes!);
        Assert.Equal((Id3, 2), (s.EventoId, s.VendedorId));
        Assert.Equal([(1004, 1)], s.Variantes);
    }

    [Fact] // Referencia: si el escritor cambia sin querer, esto se pone rojo. Cambiarlo a propósito = regrabar Y avisar.
    public void El_escritor_produce_exactamente_el_contrato_v1()
    {
        // Escena 42: v1 ganó «ocurrioEn» (opcional y compatible). La referencia se REGRABÓ a propósito (hormona-*.v1-con-hora);
        // las v1 anteriores, sin hora, quedan grabadas porque los lectores tienen que seguir entendiéndolas.
        var hora = DateTimeOffset.Parse("2026-12-19T15:00:00Z");
        Assert.Equal(Grabaciones.Leer("hormona-PedidoCreado.v1-con-hora.json"),
            System.Text.Encoding.UTF8.GetString(ContratoHormonas.Escribir(new PedidoCreado(951, 8, 64000m, 12, "CLP") { EventoId = Id1, OcurrioEn = hora })));
        Assert.Equal(Grabaciones.Leer("hormona-PedidoEnviado.v1-con-hora.json"),
            System.Text.Encoding.UTF8.GetString(ContratoHormonas.Escribir(new PedidoEnviado(951, 8, [(22, 2), (33, 1)], [(22, 2), (1004, 1)]) { EventoId = Id2, OcurrioEn = hora })));
        Assert.Equal(Grabaciones.Leer("hormona-SubPedidoEnviado.v1-con-hora.json"),
            System.Text.Encoding.UTF8.GetString(ContratoHormonas.Escribir(new SubPedidoEnviado(951, 8, 2, [(1004, 1)]) { EventoId = Id3, OcurrioEn = hora })));
    }

    [Theory] // Un mensaje sin hora (v0, o v1 anterior a la escena 42) no la inventa
    [InlineData("v0")]
    [InlineData("v1")]
    public void Sin_hora_en_el_cuerpo_OcurrioEn_queda_null(string version) =>
        Assert.Null(((IHormona)ContratoHormonas.Leer(typeof(PedidoCreado), Grabado($"hormona-PedidoCreado.{version}.json"))).OcurrioEn);

    [Fact]
    public void Con_hora_en_el_cuerpo_se_lee_exacta() =>
        Assert.Equal(DateTimeOffset.Parse("2026-12-19T15:00:00Z"),
                     ((IHormona)ContratoHormonas.Leer(typeof(PedidoCreado), Grabado("hormona-PedidoCreado.v1-con-hora.json"))).OcurrioEn);

    [Fact] // Lo que v0 arrastraba sin querer ya no viaja
    public void V1_no_lleva_tuplas_ni_propiedades_calculadas()
    {
        var v1 = string.Concat(new[] { "PedidoCreado", "PedidoEnviado", "SubPedidoEnviado" }.Select(t => Grabaciones.Leer($"hormona-{t}.v1.json")));

        Assert.DoesNotContain("Item1", v1);
        Assert.DoesNotContain("TotalConMoneda", v1);
    }

    [Fact] // Lector tolerante: un v2 que AGREGA campos se lee sin cambiar nada (mensaje construido, no grabado)
    public void Un_campo_desconocido_se_ignora()
    {
        var v2 = """{"version":2,"eventoId":"0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c09","pedidoId":960,"clienteId":8,"total":10,"moneda":"USD","canal":"app","cupon":{"codigo":"X"}}"""u8;

        var e = (PedidoCreado)ContratoHormonas.Leer(typeof(PedidoCreado), v2);

        Assert.Equal((960, 10m, "USD"), (e.PedidoId, e.Total, e.Moneda));
    }

    [Fact] // Lo opcional que falta queda en null; sin eventoId, vale el MessageId del sobre (mensaje construido)
    public void Lo_opcional_falta_y_el_id_sale_del_sobre()
    {
        var minimo = """{"pedidoId":961,"clienteId":8,"lineas":[{"productoId":22,"cantidad":1}]}"""u8;

        var e = (PedidoEnviado)ContratoHormonas.Leer(typeof(PedidoEnviado), minimo, messageId: Id2.ToString());

        Assert.Null(e.Variantes);
        Assert.Equal(Id2, e.EventoId);
    }

    [Theory] // Lo obligatorio que falta es un sobre ilegible: JsonException → muertos sin reintentar
    [InlineData("""{"eventoId":"0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c01","clienteId":8,"total":10}""")]
    [InlineData("""{"pedidoId":1,"clienteId":8,"total":10}""")]
    [InlineData("""[1,2,3]""")]
    [InlineData("""{"eventoId":"no-es-un-guid","pedidoId":1,"clienteId":8,"total":10}""")]
    [InlineData("""{"eventoId":"0b9c3f1e-6a2d-4c8e-9f10-2a7b5d3e4c01","pedidoId":"abc","clienteId":8,"total":10}""")]
    public void Lo_obligatorio_que_falta_no_se_inventa(string cuerpo) =>
        Assert.Throws<JsonException>(() => ContratoHormonas.Leer(typeof(PedidoCreado), System.Text.Encoding.UTF8.GetBytes(cuerpo)));

    [Fact]
    public void Cada_hormona_tiene_un_nombre_estable_en_el_cable()
    {
        Assert.Equal("musa.pedido.creado", ContratoHormonas.NombreDe(typeof(PedidoCreado)));
        Assert.Equal("musa.pedido.enviado", ContratoHormonas.NombreDe(typeof(PedidoEnviado)));
        Assert.Equal("musa.subpedido.enviado", ContratoHormonas.NombreDe(typeof(SubPedidoEnviado)));
    }
}
