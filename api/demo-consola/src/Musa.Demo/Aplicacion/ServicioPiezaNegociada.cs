using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Aplicacion;

/// <summary>
/// Escena 31 · aceptar una oferta sobre una pieza ÚNICA. Mientras se negocia, la obra sigue a la venta: nadie la bloquea
/// por abrir una negociación (DC36). Pero ACEPTAR es prometerla, y no se promete lo que no se tiene. Por eso el orden es:
///   1. apartar la obra (atómico, escena 18) para el pedido del comprador, hasta que venza el acuerdo;
///   2. aceptar (la célula Negociacion valida turno, piso y vencimiento);
///   3. tomar el acuerdo (uso único, escena 29) y agregar la línea (la membrana del Pedido).
/// Si la obra ya no está, no se acepta y la negociación sigue abierta. Si la negociación no acepta, la obra se suelta.
/// G13 (provisional): aceptar aparta la obra por la vigencia del acuerdo (24 h) para que el comprador pague.
/// </summary>
public sealed class ServicioPiezaNegociada(IRegistroReservas reservas, IRegistroAcuerdos acuerdos)
{
    public Resultado<Pedido> AceptarYApartar(Negociacion negociacion, Parte quien, IEnumerable<Ejemplar> ejemplares,
                                             int pedidoId, DateTimeOffset ahora)
    {
        var variante = negociacion.Variante;
        if (!variante.PorEjemplar)
            return Resultado<Pedido>.Falla($"«{variante.Descripcion}» no se vende por ejemplar: Aceptar y ServicioAcuerdos alcanzan.");

        if (negociacion.Estado != EstadoNegociacion.Abierta) // antes de reservar: si no, la compensación soltaría una reserva ajena
            return Resultado<Pedido>.Falla($"La negociación está {negociacion.Estado}.");

        // 1. Apartar primero.
        var vence = ahora + Negociacion.VigenciaDelAcuerdo;
        var ejemplar = ejemplares.Where(e => e.VarianteId == variante.VarianteId)
                                 .FirstOrDefault(e => reservas.IntentarReservar(e.EjemplarId, pedidoId, vence, ahora));
        if (ejemplar is null)
            return Resultado<Pedido>.Falla($"«{variante.Descripcion}» ya no está disponible: se vendió o la apartó otro comprador. La negociación sigue abierta.");

        // 2. Aceptar. Si la célula dice que no, se suelta la obra (compensación).
        var acuerdo = negociacion.Aceptar(quien, ahora);
        if (!acuerdo.Exito)
        {
            reservas.Liberar(ejemplar.EjemplarId, pedidoId);
            return Resultado<Pedido>.Falla(acuerdo.Error!);
        }

        // 3. Con la obra apartada y el acuerdo recién nacido, nada de esto puede fallar por una regla de negocio:
        //    si falla, es un error de programación y se lanza (Resultado es para reglas, no para bugs).
        if (!acuerdos.IntentarUsar(acuerdo.Valor!.NegociacionId, pedidoId))
            throw new InvalidOperationException($"El acuerdo {acuerdo.Valor.NegociacionId} nació usado.");
        var pedido = Pedido.EnLinea(pedidoId, negociacion.ClienteId, ahora.DateTime, moneda: variante.Moneda);
        var linea = pedido.AgregarEjemplarAcordado(variante, ejemplar, acuerdo.Valor, ahora);
        if (!linea.Exito)
            throw new InvalidOperationException($"La membrana rechazó un acuerdo recién aceptado: {linea.Error}");
        return Resultado<Pedido>.Ok(pedido);
    }
}
