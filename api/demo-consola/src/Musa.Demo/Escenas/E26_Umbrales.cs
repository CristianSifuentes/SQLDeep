using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Escenas;

public sealed class E26_Umbrales : IEscena
{
    public int Numero => 26;
    public string Titulo => "Umbrales con moneda: «desde 2,000» ¿2,000 qué? (R15)";
    public string Idea => "Un porcentaje no tiene moneda; un umbral o un monto fijo sí. Se definen por moneda, los decide el negocio y nunca se convierten solos.";
    public string Analogia => "Un termostato calibrado en °F: si lo mueves a un país que piensa en °C sin recalibrarlo, enciende la calefacción a 70 grados. Cada escala necesita su propia marca.";
    public (string, string) Entrevista => (
        "Tu tienda empieza a vender en pesos chilenos. ¿Qué se rompe sin dar ningún error?",
        "Los umbrales y montos fijos: «10 % desde 2,000» o «envío 15» eran dólares sin decirlo, y 2,000 CLP son unos 2 dólares. "
        + "Los porcentajes no tienen moneda; los umbrales sí. Los modelo como un valor por moneda que define el negocio (redondo y estable, "
        + "no el tipo de cambio del día) y, si falta la moneda, la regla falla con nombre en vez de comparar peras con manzanas.");

    // EJEMPLO: la lámina en CLP de la escena 16. Los montos en CLP de abajo los decidiría el negocio; aquí son ilustrativos.
    private static readonly Variante Lamina = new(2001, 37, "ILUS-002-CL", "Lámina Flora Andina", Variante.SinAtributos, 32000m, 10, "CLP");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · los montos que eran dólares sin decirlo");
        foreach (var u in new[] { DescuentoCorporativo.DesdeBase, TarifasEnvio.Base, TarifasEnvio.MinimoFragil, TarifasEnvio.SeguroDesde,
                                  TarifasEnvio.Certificado, TarifasEnvio.Internacional, ProgramaLealtad.PuntoCadaBase })
            Ui.Info($"{u.Nombre,-30} {u}");
        Ui.Nota("Antes eran 2000m, 15m, 10m, 500m, 25m, 40m y 100m sueltos en el código. El número no cambió: ahora dice su moneda.");

        Ui.Paso("El bug silencioso: un cliente corporativo compra 2 láminas en CLP");
        var pedido = new Pedido(926, 3, 4, 4, DateTime.Now, moneda: "CLP");
        pedido.AgregarLinea(Lamina, 2);
        IReglaDescuento corporativo = new DescuentoCorporativo();
        Ui.Info($"Subtotal: {Ui.Dinero(pedido.SubtotalConMoneda)} (EJEMPLO; del orden de decenas de USD)");
        Ui.Mal($"Antes (decimal):  64,000 ≥ 2,000 → descuento de {corporativo.Calcular(pedido.Subtotal):N2} CLP: el umbral se comparó en la escala equivocada");
        Ui.Ok($"Ahora (Dinero):   {corporativo.Calcular(pedido.SubtotalConMoneda).Error}");

        Ui.Paso("Un porcentaje no tiene moneda");
        IReglaDescuento premium = new DescuentoPremium();
        Ui.Ok($"Premium 5 % de {Ui.Dinero(pedido.SubtotalConMoneda)} → {Ui.Dinero(premium.Calcular(pedido.SubtotalConMoneda).Valor!)}: correcto en cualquier moneda");

        Ui.Paso("El negocio define el umbral en CLP (EJEMPLO), redondo y estable");
        var enClp = DescuentoCorporativo.DesdeBase.Con("CLP", 1_800_000m);
        IReglaDescuento corporativoClp = DescuentoCorporativo.ConUmbral(enClp);
        Ui.Info($"{enClp.Nombre} {enClp}");
        Ui.Ok($"{Ui.Dinero(pedido.SubtotalConMoneda)} → descuento {Ui.Dinero(corporativoClp.Calcular(pedido.SubtotalConMoneda).Valor!)}: no llega al umbral");
        Ui.Ok($"{Ui.Dinero(new Dinero(2_000_000m, "CLP"))} → descuento {Ui.Dinero(corporativoClp.Calcular(new Dinero(2_000_000m, "CLP")).Valor!)}");
        Ui.Nota("¿Por qué no convertir 2,000 USD al tipo de cambio del día? Porque el umbral cambiaría cada mañana y tendría centavos: un umbral es una decisión comercial, no una conversión.");

        Ui.Paso("Envío y Lealtad");
        var cotizador = new CotizadorEnvio([new EnvioBase(), new EnvioInternacional()]);
        var chile = new Pais(2, "CL", "Chile", "América del Sur");
        var contexto = new ContextoEnvio(new Producto(37, "ILUS-002", "Lámina Flora Andina", 4, 34.99m, 10), chile, chile);
        Ui.Ok($"Cotizar en USD → {string.Join(", ", cotizador.Cotizar(contexto, "USD").Valor!.Select(c => $"{c.Cargo} {Ui.Dinero(c.Monto)}"))}");
        Ui.Mal($"Cotizar en CLP → {cotizador.Cotizar(contexto, "CLP").Error}");
        var lealtad = ProgramaLealtad.ConUmbral(ProgramaLealtad.PuntoCadaBase.Con("CLP", 90_000m));
        await lealtad.AlCrearseUnPedido(new PedidoCreado(927, 2, 270_000m, null, "CLP"), ct);

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Umbral (Dominio), TarifasEnvio, IReglaDescuento.Calcular(Dinero) con cuerpo por defecto, CotizadorEnvio.Cotizar(…, moneda), esta escena");
        Ui.Info("Ajustado:   Corporativo y Lealtad leen su Umbral (el constructor público no cambió; otra moneda entra por ConUmbral); ServicioPedidos descuenta con Dinero");
        Ui.Ok("Sin tocar:  Regular, Premium, VIP (un porcentaje no tiene moneda), la calculadora, el registro en DI y las escenas 1–25");

        Ui.Paso("La base (expandir)");
        Ui.Info("1. Umbrales (Clave, Moneda CHAR(3), Monto, VigenteDesde), PK (Clave, Moneda, VigenteDesde)");
        Ui.Info("2. Rellenar con los de hoy en USD: Corporativo 2000, EnvioBase 15, … , LealtadPuntoCada 100");
        Ui.Info("3. Una moneda nueva = filas nuevas que aprueba el negocio, no un deploy");
        Ui.Nota("G11 · ¿Quién define los umbrales y tarifas en cada moneda, y cada cuánto se revisan? Abierta: hoy solo existen en USD.");
    }
}
