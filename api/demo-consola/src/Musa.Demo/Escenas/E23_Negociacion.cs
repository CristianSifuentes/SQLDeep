using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E23_Negociacion : IEscena
{
    public int Numero => 23;
    public string Titulo => "Negociación: una célula nueva con turnos, tope de rondas y un piso que nunca se revela";
    public string Idea => "«Precio negociado» es una conversación con reglas. Su resultado es un acuerdo para un cliente y una variante, que el pedido valida.";
    public string Analogia => "Señalización con retroalimentación: cada señal provoca una respuesta, y un umbral interno, que nadie ve desde afuera, decide cuándo se activa.";
    public (string, string) Entrevista => (
        "¿Cómo modelas un precio negociado sin ensuciar el pedido?",
        "Como una célula aparte con su máquina de estados: turnos, sin retroceder, tope de rondas y vencimiento. El piso del vendedor "
        + "lo valida el sistema pero nunca se expone. El resultado es un AcuerdoDePrecio para un cliente y una variante, con fecha de "
        + "vencimiento; el pedido lo valida y guarda el precio como foto. Comprar a precio de lista es una negociación de cero rondas.");

    // EJEMPLO: la xilografía enmarcada de la galería (escena 17), con un piso secreto de 160.
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
        new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: 2);
    private static Dinero D(decimal m) => Dinero.EnBase(m);

    public Task EjecutarAsync(CancellationToken ct)
    {
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));

        Ui.Paso("Caso más simple: comprar a precio de lista es una negociación de cero rondas");
        var deLista = Pedido.EnLinea(913, 8, DateTime.Now);
        deLista.AgregarLinea(Enmarcada, 1);
        Ui.Ok($"AgregarLinea, como siempre → {Ui.Dinero(deLista.TotalConMoneda)}");

        Ui.Paso($"Una negociación (EJEMPLO): {Enmarcada.Descripcion}, lista {Ui.Dinero(Enmarcada.Precio)}, tope de 3 rondas, 48 h");
        var n = Negociacion.Abrir(1, 8, Enmarcada, D(160m), reloj.GetUtcNow(), TimeSpan.FromHours(48)).Valor!;
        Mostrar("Comprador ofrece   $140.00", n.Ofertar(D(140m), reloj.GetUtcNow()));
        var temprano = n.Aceptar(Parte.Vendedor, reloj.GetUtcNow());
        Mostrar("Vendedor acepta    $140.00", temprano.Exito ? Resultado.Ok() : Resultado.Falla(temprano.Error!));
        reloj.Avanzar(TimeSpan.FromMinutes(20));
        Mostrar("Vendedor contra    $175.00", n.Contraofertar(D(175m), reloj.GetUtcNow()));
        Mostrar("Comprador ofrece   $130.00", n.Ofertar(D(130m), reloj.GetUtcNow()));
        Mostrar("Comprador ofrece   $165.00", n.Ofertar(D(165m), reloj.GetUtcNow()));
        var acuerdo = n.Aceptar(Parte.Vendedor, reloj.GetUtcNow());
        Mostrar("Vendedor acepta    $165.00", acuerdo.Exito ? Resultado.Ok() : Resultado.Falla(acuerdo.Error!));
        Ui.Info($"Estado: {n.Estado} · acuerdo para el cliente {acuerdo.Valor!.ClienteId} por {Ui.Dinero(acuerdo.Valor.Precio)}, válido hasta {acuerdo.Valor.Vence:dd/MM HH:mm} UTC");
        Ui.Nota("El piso (160) nunca aparece en un mensaje: «está por debajo de lo que el vendedor puede aceptar». El sistema valida; nadie lo ve.");

        Ui.Paso("El acuerdo entra al pedido como foto");
        var pedido = Pedido.EnLinea(914, 8, DateTime.Now);
        Mostrar("Otro cliente usa el acuerdo", Pedido.EnLinea(915, 6, DateTime.Now).AgregarAcordado(Enmarcada, acuerdo.Valor, reloj.GetUtcNow()));
        Mostrar("El cliente 8 lo usa", pedido.AgregarAcordado(Enmarcada, acuerdo.Valor, reloj.GetUtcNow()));
        Mostrar("Lo usa otra vez", pedido.AgregarAcordado(Enmarcada, acuerdo.Valor, reloj.GetUtcNow()));
        var galeria = new Vendedor(2, "Galería Cerro Alegre (ejemplo)", 2, 0.20m);
        var sub = pedido.SubPedidoDe(2)!;
        Ui.Ok($"Línea a {Ui.Dinero(pedido.Lineas[0].PrecioUnitario)} · comisión Musa {Ui.Dinero(galeria.ComisionSobre(sub.Subtotal))} · a liquidar {Ui.Dinero(sub.Subtotal - galeria.ComisionSobre(sub.Subtotal))}");
        reloj.Avanzar(TimeSpan.FromDays(2));
        Mostrar("Dos días después", Pedido.EnLinea(916, 8, DateTime.Now).AgregarAcordado(Enmarcada, acuerdo.Valor, reloj.GetUtcNow()));

        Ui.Paso("El tope de rondas: el sistema corta");
        var larga = Negociacion.Abrir(2, 8, Enmarcada, D(160m), reloj.GetUtcNow(), TimeSpan.FromHours(48), topeDeRondas: 2).Valor!;
        larga.Ofertar(D(100m), reloj.GetUtcNow()); larga.Contraofertar(D(185m), reloj.GetUtcNow());
        larga.Ofertar(D(110m), reloj.GetUtcNow()); larga.Contraofertar(D(180m), reloj.GetUtcNow());
        Mostrar("Tercera oferta con tope 2", larga.Ofertar(D(120m), reloj.GetUtcNow()));

        Ui.Paso("Lo que este paso NO decide");
        Ui.Nota("G9 · ¿El piso es por variante o por negociación? ¿Quién lo define en una galería? Provisional: por negociación, lo define el vendedor.");
        Ui.Nota("Un acuerdo se puede usar en un solo pedido de verdad: hoy lo garantiza el pedido; entre pedidos hace falta un registro atómico, como la reserva (escena 18).");
        Ui.Nota("Negociar una pieza ÚNICA exige combinar el acuerdo con su reserva: todavía no está soportado y la membrana lo dice.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Negociacion (célula), AcuerdoDePrecio, Pedido.AgregarAcordado, DetallePedido.NegociacionId (opcional, al final), esta escena");
        Ui.Info("Ajustado:   AgregarLinea no fusiona una línea de lista con una negociada");
        Ui.Ok("Sin tocar:  ServicioPedidos, comisiones, el bus y las escenas 1–22: comprar a precio de lista es como siempre");

        Ui.Paso("La base (expandir)");
        Ui.Info("Negociaciones (Id, ClienteID, VarianteID, Estado, Vence, PisoVendedor) · Propuestas (NegociacionID, Ronda, Parte, Monto, Momento), solo se agregan filas");
        Ui.Info("DetallePedidos.NegociacionID NULL: de qué acuerdo salió el precio (trazabilidad para auditar descuentos)");
        return Task.CompletedTask;
    }

    private static void Mostrar(string accion, Resultado r)
    {
        if (r.Exito) Ui.Ok($"{accion,-28} → aceptado");
        else Ui.Mal($"{accion,-28} → {r.Error}");
    }
}
