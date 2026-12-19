using Musa.Demo.Dominio;

namespace Musa.Demo.Liquidaciones;

// Escena 24 · liquidar es pagarle a un vendedor lo que vendió, menos la comisión. Mueve dinero de TERCEROS, así que aquí
// se juntan todas las reglas que veníamos escribiendo: el sistema propone, una persona firma, el pago se ejecuta en una
// vuelta posterior (bandeja de salida, DC23), con clave de idempotencia ante la pasarela, y lo que falla demasiadas veces
// va a mensajes muertos (R19) para que lo vea una persona. Nada se corrige con UPDATE: se agregan asientos.

public enum EstadoLiquidacion { Propuesta, Aprobada, Pagada, Rechazada }

/// <summary>Una línea por sub-pedido del vendedor. Neto = lo que se le paga.</summary>
public sealed record LineaLiquidacion(int PedidoId, Dinero Subtotal, Dinero Comision)
{
    public Dinero Neto => Subtotal - Comision;
}

/// <summary>Lo que se le manda a la pasarela. La clave es estable: reintentar con ella nunca paga dos veces.</summary>
public sealed record OrdenDePago(string ClaveIdempotencia, int LiquidacionId, int VendedorId, Dinero Monto);

/// <summary>Puerto hacia la pasarela de pagos (un ente externo, escena 15). En producción: el API de transferencias del proveedor.</summary>
public interface IPasarelaPagos
{
    Task<Resultado<string>> TransferirAsync(OrdenDePago orden, CancellationToken ct = default);
}

/// <summary>La célula. Sus montos se fijan al proponerla y no cambian; solo avanza de estado por mensajes.</summary>
public sealed class Liquidacion
{
    public int LiquidacionId { get; }
    public int VendedorId { get; }
    public IReadOnlyList<LineaLiquidacion> Lineas { get; }
    public EstadoLiquidacion Estado { get; private set; } = EstadoLiquidacion.Propuesta;
    public string? AprobadaPor { get; private set; }
    public string? ReferenciaPago { get; private set; }

    public Dinero Total => Lineas.Select(l => l.Neto).Aggregate((a, b) => a + b);
    public string ClaveIdempotencia => $"liquidacion-{LiquidacionId}";

    private Liquidacion(int id, int vendedorId, IReadOnlyList<LineaLiquidacion> lineas)
    {
        LiquidacionId = id;
        VendedorId = vendedorId;
        Lineas = lineas;
    }

    /// <summary>
    /// El SISTEMA propone: de cada pedido toma solo la parte del vendedor (su sub-pedido) y calcula subtotal,
    /// comisión y neto. Lo que no se despachó no se liquida; lo de otros vendedores no se ve.
    /// Escena 25 (R17): "despachado" es el estado del SUB-PEDIDO. La galería cobra cuando sale lo suyo, no cuando sale lo de Musa.
    /// </summary>
    public static Resultado<Liquidacion> Proponer(int id, Vendedor vendedor, IEnumerable<Pedido> pedidos)
    {
        var lista = pedidos.ToList();
        if (lista.Any(p => p.SubPedidoDe(vendedor.VendedorId)?.Estado is EstadoPedido.EnProceso or EstadoPedido.Cancelado))
            return Resultado<Liquidacion>.Falla("Solo se liquida lo que ya se despachó.");
        if (lista.Select(p => p.PedidoId).Distinct().Count() != lista.Count)
            return Resultado<Liquidacion>.Falla("Un pedido no se liquida dos veces en la misma liquidación.");

        var subPedidos = lista.Select(p => (p.PedidoId, Sub: p.SubPedidoDe(vendedor.VendedorId))).Where(s => s.Sub is not null).ToList();
        if (subPedidos.Count == 0) return Resultado<Liquidacion>.Falla("No hay nada de este vendedor que liquidar.");
        if (subPedidos.Select(s => s.Sub!.Subtotal.Moneda).Distinct().Count() > 1)
            return Resultado<Liquidacion>.Falla("Una liquidación va en una sola moneda.");

        var lineas = subPedidos.Select(s => new LineaLiquidacion(s.PedidoId, s.Sub!.Subtotal, vendedor.ComisionSobre(s.Sub.Subtotal))).ToList();
        return Resultado<Liquidacion>.Ok(new Liquidacion(id, vendedor.VendedorId, lineas));
    }

    /// <summary>Una PERSONA firma. "sistema" no firma: el modelo propone, el sistema valida, el humano firma.</summary>
    public Resultado<OrdenDePago> Aprobar(string persona)
    {
        if (Estado != EstadoLiquidacion.Propuesta) return Resultado<OrdenDePago>.Falla($"La liquidación está {Estado}.");
        if (string.IsNullOrWhiteSpace(persona) || persona.Trim().Equals("sistema", StringComparison.OrdinalIgnoreCase))
            return Resultado<OrdenDePago>.Falla("Una liquidación la aprueba una persona con nombre, nunca el sistema.");
        Estado = EstadoLiquidacion.Aprobada;
        AprobadaPor = persona.Trim();
        return Resultado<OrdenDePago>.Ok(new OrdenDePago(ClaveIdempotencia, LiquidacionId, VendedorId, Total));
    }

    /// <summary>Solo desde Aprobada: nunca se paga algo que nadie firmó.</summary>
    public Resultado MarcarPagada(string referencia)
    {
        if (Estado == EstadoLiquidacion.Pagada && referencia == ReferenciaPago) return Resultado.Ok(); // la misma confirmación, otra vez
        if (Estado != EstadoLiquidacion.Aprobada) return Resultado.Falla($"Solo se paga una liquidación aprobada (esta está {Estado}).");
        Estado = EstadoLiquidacion.Pagada;
        ReferenciaPago = referencia;
        return Resultado.Ok();
    }

    public Resultado Rechazar()
    {
        if (Estado != EstadoLiquidacion.Propuesta) return Resultado.Falla($"La liquidación está {Estado}.");
        Estado = EstadoLiquidacion.Rechazada;
        return Resultado.Ok();
    }
}

/// <summary>Un asiento. El libro solo AGREGA: un error se corrige con un reverso y un asiento nuevo, nunca editando.</summary>
public sealed record Movimiento(int VendedorId, Dinero Monto, string Concepto, string Referencia);

public sealed class LibroMayor
{
    private readonly List<Movimiento> _movimientos = [];
    private readonly Lock _candado = new();

    public IReadOnlyList<Movimiento> Movimientos { get { lock (_candado) return [.. _movimientos]; } }

    public void Registrar(Movimiento m) { lock (_candado) _movimientos.Add(m); }

    public void Reversar(Movimiento m, string motivo) =>
        Registrar(m with { Monto = m.Monto * -1m, Concepto = $"Reverso: {motivo}", Referencia = $"rev-{m.Referencia}" });

    public Dinero SaldoDe(int vendedorId, string moneda) =>
        Movimientos.Where(m => m.VendedorId == vendedorId && m.Monto.Moneda == moneda)
                   .Select(m => m.Monto).Aggregate(Dinero.Cero(moneda), (a, b) => a + b);
}
