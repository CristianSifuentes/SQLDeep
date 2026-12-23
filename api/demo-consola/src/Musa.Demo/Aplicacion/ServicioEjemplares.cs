using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Aplicacion;

/// <summary>
/// Caso de uso "apartar un ejemplar para un pedido". Orquesta dos garantías distintas:
///   - que NADIE MÁS lo tenga: el registro de reservas, atómico (la base, en producción);
///   - que el PEDIDO lo acepte: la membrana del Pedido (estado, moneda, que no esté repetido).
/// Si el pedido lo rechaza después de reservar, la reserva se libera (compensación): nunca queda un ejemplar huérfano.
/// </summary>
public sealed class ServicioEjemplares(IRegistroReservas reservas, TimeProvider reloj)
{
    public static readonly TimeSpan DuracionReserva = TimeSpan.FromMinutes(15);

    public Resultado<Ejemplar> Apartar(Pedido pedido, Variante variante, IEnumerable<Ejemplar> ejemplares)
    {
        var ahora = reloj.GetUtcNow();
        foreach (var ejemplar in ejemplares.Where(e => e.VarianteId == variante.VarianteId))
        {
            if (!reservas.IntentarReservar(ejemplar.EjemplarId, pedido.PedidoId, ahora + DuracionReserva, ahora))
                continue;

            var r = pedido.AgregarEjemplar(variante, ejemplar);
            if (r.Exito) return Resultado<Ejemplar>.Ok(ejemplar);

            reservas.Liberar(ejemplar.EjemplarId, pedido.PedidoId); // compensación
            return Resultado<Ejemplar>.Falla(r.Error!);
        }
        return Resultado<Ejemplar>.Falla($"«{variante.Descripcion}» está agotada: todos sus ejemplares están apartados o vendidos.");
    }

    /// <summary>Al enviarse el pedido, el apartado se vuelve venta: deja de vencer.</summary>
    public bool ConfirmarVenta(Pedido pedido) =>
        pedido.Lineas.Where(l => l.EjemplarId is not null).All(l => reservas.Confirmar(l.EjemplarId!.Value, pedido.PedidoId));
}
