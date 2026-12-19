using Musa.Demo.Dominio;
using Musa.Demo.Liquidaciones;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E24_Liquidaciones : IEscena
{
    public int Numero => 24;
    public string Titulo => "Liquidaciones: pagarle a un tercero sin pagar dos veces ni sin firma";
    public string Idea => "El sistema propone, una persona firma y el pago ocurre después, con una clave que hace imposible pagar dos veces.";
    public string Analogia => "La coagulación: una cascada de pasos donde cada uno exige el anterior. Saltarse uno es tan grave como no detenerse nunca.";
    public (string, string) Entrevista => (
        "¿Cómo diseñas el pago a un vendedor de tu marketplace?",
        "El sistema calcula la liquidación (solo lo despachado, menos la comisión) y una persona la aprueba. Aprobar y encolar la "
        + "orden son una sola transacción (bandeja de salida); el pago ocurre en una vuelta posterior, con una clave de idempotencia "
        + "estable para que un reintento tras un tiempo agotado no pague dos veces. Tras N fallas va a mensajes muertos para revisión humana, "
        + "y el libro mayor solo agrega asientos: un error se corrige con un reverso.");

    // EJEMPLOS: la galería de la escena 17 y dos pedidos en línea despachados (uno a precio de lista, otro negociado en la 23).
    private static readonly Vendedor Galeria = new(2, "Galería Cerro Alegre (ejemplo)", 2, 0.20m);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
        new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: 2);
    private static readonly Variante Bloc = new(22, 22, "MAT-003", "Bloc de Acuarela 300 g", Variante.SinAtributos, 22.99m, 180);

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var hoy = DateTimeOffset.UtcNow;
        var deLista = Pedido.EnLinea(917, 8, DateTime.Now);
        deLista.AgregarLinea(Enmarcada, 1);
        deLista.AgregarLinea(Bloc, 2);
        deLista.Enviar();
        var negociado = Pedido.EnLinea(918, 8, DateTime.Now);
        negociado.AgregarAcordado(Enmarcada, new AcuerdoDePrecio(1, 8, 1004, Dinero.EnBase(165m), hoy.AddHours(24)), hoy);
        negociado.Enviar();
        var sinEnviar = Pedido.EnLinea(919, 8, DateTime.Now);
        sinEnviar.AgregarLinea(Enmarcada, 1);

        Ui.Paso("1 · El sistema PROPONE (solo lo despachado, solo lo de la galería)");
        Ui.Mal($"Con el pedido #919 sin despachar → {Liquidacion.Proponer(1, Galeria, [sinEnviar]).Error}");
        var liquidacion = Liquidacion.Proponer(1, Galeria, [deLista, negociado]).Valor!;
        foreach (var l in liquidacion.Lineas)
            Ui.Info($"Pedido #{l.PedidoId}: subtotal {Ui.Dinero(l.Subtotal),9} − comisión {Ui.Dinero(l.Comision),7} = {Ui.Dinero(l.Neto),9}");
        Ui.Ok($"Liquidación #{liquidacion.LiquidacionId}: {Ui.Dinero(liquidacion.Total)} a la galería · el bloc de Musa del pedido #917 no aparece");

        var pasarela = new PasarelaPagosSimulada { CobrarSinResponder = true };
        var libro = new LibroMayor();
        var servicio = new ServicioLiquidaciones(pasarela, libro);
        servicio.Registrar(liquidacion);

        Ui.Paso("2 · Una PERSONA firma; el pago NO ocurre en el mismo paso");
        Ui.Mal($"Pagar sin firma → {liquidacion.MarcarPagada("TRX-0000").Error}");
        Ui.Mal($"Firma «sistema» → {servicio.Aprobar(1, "sistema").Error}");
        Ui.Ok($"Firma «Ana (Finanzas)» → {(servicio.Aprobar(1, "Ana (Finanzas)").Exito ? "aprobada" : "no")} · órdenes en la bandeja de salida: {servicio.Pendientes.Count} · transferencias hechas: {pasarela.Transferencias}");
        Ui.Nota("Aprobar y encolar son una sola transacción (DC23): si el proceso se cae ahora, la orden sigue ahí y se paga en la próxima vuelta.");

        Ui.Paso("3 · La vuelta posterior, con la trampa clásica: la pasarela transfiere y se corta la respuesta");
        await servicio.ProcesarBandejaAsync(ct);
        Ui.Mal($"Vuelta 1: tiempo agotado · ¿se pagó? La pasarela ya hizo {pasarela.Transferencias} transferencia · la orden sigue pendiente ({servicio.Pendientes.Count})");
        await servicio.ProcesarBandejaAsync(ct);
        Ui.Ok($"Vuelta 2: reintento con la clave «{liquidacion.ClaveIdempotencia}» → la pasarela la reconoce · transferencias: {pasarela.Transferencias} · estado: {liquidacion.Estado} ({liquidacion.ReferenciaPago})");
        Ui.Nota("Sin la clave, el reintento habría sido una segunda transferencia: un pago doble a un tercero.");

        Ui.Paso("4 · Lo que falla demasiado va a mensajes muertos (R19)");
        var otra = Liquidacion.Proponer(2, Galeria, [negociado]).Valor!;
        var caida = new ServicioLiquidaciones(new PasarelaPagosSimulada { FallarProximas = 10 }, new LibroMayor());
        caida.Registrar(otra);
        caida.Aprobar(2, "Ana (Finanzas)");
        for (var i = 0; i < ServicioLiquidaciones.MaxIntentos; i++) await caida.ProcesarBandejaAsync(ct);
        Ui.Mal($"Liquidación #2: {caida.MensajesMuertos[0].Motivo} → mensajes muertos · estado {otra.Estado}: firmada, no pagada, a la vista de una persona");

        Ui.Paso("5 · El libro mayor solo agrega");
        var malo = new Movimiento(2, Dinero.EnBase(10m), "Ajuste con concepto equivocado", "AJ-0001");
        libro.Registrar(malo);
        libro.Reversar(malo, "concepto equivocado");
        foreach (var m in libro.Movimientos)
            Ui.Info($"{m.Referencia,-12} {m.Concepto,-38} {Ui.Dinero(m.Monto),10}");
        Ui.Ok($"Saldo pagado a la galería: {Ui.Dinero(libro.SaldoDe(2, "USD"))} = la liquidación · el error y su reverso quedan en el historial");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   módulo Liquidaciones/ (Liquidacion, ServicioLiquidaciones con bandeja de salida y mensajes muertos, LibroMayor), PasarelaPagosSimulada, esta escena");
        Ui.Ok("Sin tocar:  Pedido, comisiones (escena 17), negociación (escena 23), el bus y las escenas 1–23");

        Ui.Paso("En la base");
        Ui.Info("Liquidaciones + LineasLiquidacion; BandejaDeSalida (Id, Tipo, Contenido, Intentos, Estado) insertada en la MISMA transacción que la aprobación");
        Ui.Info("Pagos con UNIQUE (ClaveIdempotencia) · LibroMayor solo con INSERT (DENY UPDATE, DELETE): corregir es agregar un reverso");
    }
}
