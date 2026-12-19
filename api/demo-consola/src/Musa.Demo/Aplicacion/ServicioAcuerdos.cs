using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Aplicacion;

/// <summary>
/// Escena 29 · caso de uso «comprar a precio acordado». Orquesta dos garantías, igual que ServicioEjemplares:
///   - que el acuerdo no se haya usado en NINGÚN otro pedido: el registro, atómico;
///   - que ESTE pedido lo acepte (cliente, variante, vigencia, moneda): la membrana del Pedido.
/// Si el pedido lo rechaza después de tomarlo, se libera (compensación): un acuerdo nunca queda tomado por nadie.
/// </summary>
public sealed class ServicioAcuerdos(IRegistroAcuerdos registro)
{
    public Resultado Usar(Pedido pedido, Variante variante, AcuerdoDePrecio acuerdo, DateTimeOffset ahora)
    {
        if (!registro.IntentarUsar(acuerdo.NegociacionId, pedido.PedidoId))
            return Resultado.Falla($"Ese precio acordado ya se usó en el pedido #{registro.UsadoPor(acuerdo.NegociacionId)}: vale para una compra.");

        var r = pedido.AgregarAcordado(variante, acuerdo, ahora);
        if (!r.Exito) registro.Liberar(acuerdo.NegociacionId, pedido.PedidoId); // compensación
        return r;
    }

    /// <summary>
    /// G12 (provisional): si el pedido se cancela, sus acuerdos vuelven a estar disponibles. Si ya vencieron, la membrana
    /// del próximo pedido los rechazará igual. Solo libera lo de un pedido Cancelado.
    /// </summary>
    public int LiberarDe(Pedido pedido)
    {
        if (pedido.Estado != EstadoPedido.Cancelado) return 0;
        var acuerdos = pedido.Lineas.Where(l => l.NegociacionId is not null).Select(l => l.NegociacionId!.Value).ToList();
        foreach (var id in acuerdos) registro.Liberar(id, pedido.PedidoId);
        return acuerdos.Count;
    }
}
