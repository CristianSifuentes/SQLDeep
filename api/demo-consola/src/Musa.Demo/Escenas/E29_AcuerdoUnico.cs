using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E29_AcuerdoUnico(ServicioAcuerdos servicio) : IEscena
{
    public int Numero => 29;
    public string Titulo => "Un precio acordado, una compra: lo que la célula no puede ver";
    public string Idea => "Un pedido sabe lo que tiene adentro, no lo que hay en los demás. «Una sola vez entre todos los pedidos» no es regla de la célula: es una operación atómica fuera de ella.";
    public string Analogia => "Una llave de un solo uso: la cerradura de cada puerta comprueba que la llave sea la correcta, pero que no se haya usado ya en otra puerta solo lo sabe quien lleva el registro.";
    public (string, string) Entrevista => (
        "Un cliente negoció un precio especial. ¿Cómo evitas que lo use en dos compras?",
        "La validación del pedido (cliente, producto, vigencia) no alcanza: cada pedido solo se ve a sí mismo. Tomo el acuerdo con "
        + "una operación atómica antes de agregarlo (en SQL, un UPDATE condicional con @@ROWCOUNT = 1), y si el pedido lo "
        + "rechaza, lo libero. Es el mismo patrón que reservar una pieza única, y lo pruebo con cientos de pedidos a la vez.");

    // EJEMPLOS: la galería y la xilografía enmarcada de la escena 17, negociadas como en la 23.
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
        new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: 2);

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var ahora = DateTimeOffset.UtcNow;
        var acuerdo = Negociar(1, ahora);

        Ui.Paso("Auditoría · lo que la escena 23 dejó escrito");
        Ui.Info($"Acuerdo #{acuerdo.NegociacionId}: cliente {acuerdo.ClienteId}, «{Enmarcada.Descripcion}» a {Ui.Dinero(acuerdo.Precio)} (lista {Ui.Dinero(new Dinero(Enmarcada.Precio, Enmarcada.Moneda))})");
        var a = Pedido.EnLinea(931, 8, DateTime.Now);
        var b = Pedido.EnLinea(932, 8, DateTime.Now);
        Ui.Mal($"Pedido #931 → {(a.AgregarAcordado(Enmarcada, acuerdo, ahora).Exito ? "aceptado" : "no")} · pedido #932 → {(b.AgregarAcordado(Enmarcada, acuerdo, ahora).Exito ? "aceptado" : "no")}: el mismo descuento, dos veces");
        Ui.Nota("No es un bug de la membrana: cada pedido solo ve sus líneas. La regla «una vez entre todos» no le pertenece.");

        Ui.Paso("Con el caso de uso: el acuerdo se TOMA antes de agregarlo");
        Mostrar("Pedido #933 lo usa", servicio.Usar(Pedido.EnLinea(933, 8, DateTime.Now), Enmarcada, acuerdo, ahora));
        Mostrar("Pedido #934 lo intenta", servicio.Usar(Pedido.EnLinea(934, 8, DateTime.Now), Enmarcada, acuerdo, ahora));

        Ui.Paso("La carrera: 200 pedidos del cliente 8 en el mismo instante");
        var otro = Negociar(2, ahora);
        var carrera = new ServicioAcuerdos(new AcuerdosEnMemoria());
        var pedidos = Enumerable.Range(1, 200).Select(i => Pedido.EnLinea(10_000 + i, 8, DateTime.Now)).ToList();
        var r = await Task.WhenAll(pedidos.Select(p => Task.Run(() => carrera.Usar(p, Enmarcada, otro, ahora), ct)));
        Ui.Ok($"{r.Count(x => x.Exito)} ganador · {r.Count(x => !x.Exito)} rechazados con «ya se usó en el pedido #…»");

        Ui.Paso("Compensación y cancelación");
        var tercero = Negociar(3, ahora);
        Mostrar("Otro cliente lo intenta", servicio.Usar(Pedido.EnLinea(935, 6, DateTime.Now), Enmarcada, tercero, ahora));
        Ui.Info("… y el acuerdo quedó libre: el pedido lo rechazó y el caso de uso lo soltó.");
        var cancelado = Pedido.EnLinea(936, 8, DateTime.Now);
        servicio.Usar(cancelado, Enmarcada, tercero, ahora);
        cancelado.Cancelar();
        Ui.Ok($"Pedido #936 se cancela → {servicio.LiberarDe(cancelado)} acuerdo liberado (G12, provisional)");
        Mostrar("Pedido #937 lo usa", servicio.Usar(Pedido.EnLinea(937, 8, DateTime.Now), Enmarcada, tercero, ahora));

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   IRegistroAcuerdos + AcuerdosEnMemoria, ServicioAcuerdos (tomar, compensar, liberar al cancelar), esta escena");
        Ui.Info("Ajustado:   2 líneas en Program.cs");
        Ui.Ok("Sin tocar:  Pedido.AgregarAcordado, Negociacion, AcuerdoDePrecio y las escenas 1–28");

        Ui.Paso("La base");
        Ui.Info("AcuerdosDePrecio (NegociacionID, ClienteID, VarianteID, Precio, Vence, PedidoID NULL)");
        Ui.Info("Usar = UPDATE AcuerdosDePrecio SET PedidoID = @p WHERE NegociacionID = @n AND PedidoID IS NULL → gana quien obtiene @@ROWCOUNT = 1");
        Ui.Info("Liberar al cancelar = UPDATE … SET PedidoID = NULL WHERE NegociacionID = @n AND PedidoID = @p");
        Ui.Nota("¿Y un índice UNIQUE filtrado sobre DetallePedidos(NegociacionID)? Más simple, pero la línea de un pedido cancelado seguiría ahí y bloquearía G12.");
        Ui.Nota("Mismo patrón que la reserva de la escena 18 (y R3): lo que se asigna una sola vez lo decide una operación atómica.");
        Ui.Nota("G12 · Si se cancela o devuelve la compra, ¿el cliente recupera el precio acordado? Provisional: sí, mientras no venza.");
    }

    private static AcuerdoDePrecio Negociar(int id, DateTimeOffset ahora)
    {
        var n = Negociacion.Abrir(id, 8, Enmarcada, Dinero.EnBase(160m), ahora, TimeSpan.FromHours(48)).Valor!;
        n.Ofertar(Dinero.EnBase(140m), ahora);
        n.Contraofertar(Dinero.EnBase(175m), ahora);
        n.Ofertar(Dinero.EnBase(165m), ahora);
        return n.Aceptar(Parte.Vendedor, ahora).Valor!;
    }

    private static void Mostrar(string accion, Resultado r)
    {
        if (r.Exito) Ui.Ok($"{accion,-26} → aceptado a precio acordado");
        else Ui.Mal($"{accion,-26} → {r.Error}");
    }
}
