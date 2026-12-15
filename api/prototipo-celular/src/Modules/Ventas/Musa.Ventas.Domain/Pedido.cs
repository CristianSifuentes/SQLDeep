using Musa.SharedKernel;

namespace Musa.Ventas.Domain;

/// Agregado: solo se modifica por sus métodos. Protege sus invariantes (ADN).
public sealed class Pedido : Entidad
{
    private readonly List<LineaPedido> _lineas = [];

    private Pedido(int clienteId) => ClienteId = clienteId;

    public int PedidoId { get; private set; }
    public int ClienteId { get; }
    public bool Confirmado { get; private set; }
    public IReadOnlyList<LineaPedido> Lineas => _lineas;
    public decimal Total => _lineas.Sum(l => l.Subtotal);

    public static Pedido Iniciar(int clienteId) => new(clienteId);

    /// PrecioUnitario = precio de HOY, copiado al pedido (tu regla de 2FN).
    public Result AgregarLinea(int productoId, decimal precioUnitario, int cantidad)
    {
        if (Confirmado) return VentasErrores.YaConfirmado;
        if (cantidad <= 0) return VentasErrores.CantidadInvalida;
        if (_lineas.Any(l => l.ProductoId == productoId)) return VentasErrores.ProductoRepetido(productoId);
        _lineas.Add(new LineaPedido(productoId, precioUnitario, cantidad));
        return Result.Exito();
    }

    public Result Confirmar()
    {
        if (_lineas.Count == 0) return VentasErrores.SinLineas;
        Confirmado = true;
        Registrar(new PedidoRealizado(this));   // señal intracelular
        return Result.Exito();
    }

    internal void AsignarId(int id) => PedidoId = id;
}

public sealed record LineaPedido(int ProductoId, decimal PrecioUnitario, int Cantidad)
{
    public decimal Subtotal => PrecioUnitario * Cantidad;
}

/// Evento de DOMINIO: vive dentro de la célula. Application decide si se convierte en hormona.
public sealed record PedidoRealizado(Pedido Pedido) : IEventoDominio;

public static class VentasErrores
{
    public static readonly Error CantidadInvalida = Error.Validacion("Pedido.CantidadInvalida", "La cantidad debe ser mayor que 0.");
    public static readonly Error SinLineas = Error.Validacion("Pedido.SinLineas", "Un pedido necesita al menos una obra.");
    public static readonly Error YaConfirmado = Error.Conflicto("Pedido.YaConfirmado", "El pedido ya fue confirmado.");
    public static Error ProductoRepetido(int id) => Error.Validacion("Pedido.ProductoRepetido", $"La obra {id} aparece dos veces.");
}
