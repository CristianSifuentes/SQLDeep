using Musa.SharedKernel;

namespace Musa.Ventas.Domain;

/// <summary>El ciclo de vida de un pedido. En la base es un NVARCHAR ('En proceso'…); aquí, un tipo que no admite erratas.</summary>
public enum EstadoPedido { EnProceso, Enviado, Completado, Cancelado }

public enum AccionPedido { Enviar, Completar, Cancelar }

/// Agregado: solo se modifica por sus métodos. Protege sus invariantes (ADN).
public sealed class Pedido : Entidad
{
    private readonly List<LineaPedido> _lineas = [];

    private Pedido(int clienteId, int sucursalId, int empleadoId, string? notas, DateTime fecha)
    {
        ClienteId = clienteId;
        SucursalId = sucursalId;
        EmpleadoId = empleadoId;
        Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();
        FechaPedido = fecha;
        Estado = EstadoPedido.EnProceso;
    }

    private Pedido() { }   // para EF

    public int PedidoId { get; private set; }
    public int ClienteId { get; private set; }
    public int SucursalId { get; private set; }
    public int EmpleadoId { get; private set; }
    public DateTime FechaPedido { get; private set; }
    public EstadoPedido Estado { get; private set; }
    public string? Notas { get; private set; }

    /// <summary>
    /// Pedidos.Total es un dato DERIVADO (ejercicios 35 y 77): se guarda para que las lecturas sean rápidas, y el ADN lo
    /// mantiene sincronizado: cada línea que entra lo actualiza. Nadie puede asignarlo desde afuera.
    /// </summary>
    public decimal Total { get; private set; }
    public IReadOnlyList<LineaPedido> Lineas => _lineas;
    public bool Confirmado { get; private set; }

    /// <summary>DATETIME2(0): la base guarda segundos, sin fracciones. Se trunca aquí para que lo que se lee sea lo que se guardó.</summary>
    public static Pedido Iniciar(int clienteId, int sucursalId, int empleadoId, string? notas, DateTime ahora) =>
        new(clienteId, sucursalId, empleadoId, notas, ahora.AddTicks(-(ahora.Ticks % TimeSpan.TicksPerSecond)));

    /// <summary>
    /// Las reglas de las líneas SOLICITADAS, antes de reservar stock: si la solicitud es inválida, no tiene sentido tocar
    /// el inventario. Es una función pura (static): no necesita un pedido para saber que una cantidad 0 es inválida.
    /// </summary>
    public static Result ValidarSolicitud(IReadOnlyCollection<(int ProductoId, int Cantidad)> lineas) => lineas switch
    {
        { Count: 0 } => VentasErrores.SinLineas,
        _ when lineas.Any(l => l.Cantidad <= 0) => VentasErrores.CantidadInvalida,
        _ when lineas.GroupBy(l => l.ProductoId).FirstOrDefault(g => g.Count() > 1) is { } repetida => VentasErrores.ProductoRepetido(repetida.Key),
        _ => Result.Exito(),
    };

    /// PrecioUnitario = precio de HOY, copiado al pedido (tu regla de 2FN).
    // ═══ PASO 6 · [DOMAIN · célula Ventas] el ADN valida la línea
    public Result AgregarLinea(int productoId, decimal precioUnitario, int cantidad)
    {
        if (Confirmado) return VentasErrores.YaConfirmado;
        if (cantidad <= 0) return VentasErrores.CantidadInvalida;
        if (_lineas.Any(l => l.ProductoId == productoId)) return VentasErrores.ProductoRepetido(productoId);
        _lineas.Add(new LineaPedido(productoId, precioUnitario, cantidad));
        Total += precioUnitario * cantidad;
        return Result.Exito();
    }

    // ═══ PASO 7 · [DOMAIN · célula Ventas] confirmar: al menos una línea; deja la señal PedidoRealizado.
    public Result Confirmar()
    {
        if (_lineas.Count == 0) return VentasErrores.SinLineas;
        Confirmado = true;
        Registrar(new PedidoRealizado(this));
        return Result.Exito();
    }

    /// <summary>
    /// La MÁQUINA DE ESTADOS en una sola expresión: un switch sobre la TUPLA (estado actual, acción). Las transiciones
    /// válidas se leen como una tabla; cualquier otra combinación cae en el descarte (_) y es un error de negocio.
    ///     En proceso ──Enviar──▶ Enviado ──Completar──▶ Completado
    ///         └────────┴──Cancelar──▶ Cancelado
    /// </summary>
    public Result Avanzar(AccionPedido accion)
    {
        EstadoPedido? siguiente = (Estado, accion) switch
        {
            (EstadoPedido.EnProceso, AccionPedido.Enviar) => EstadoPedido.Enviado,
            (EstadoPedido.Enviado, AccionPedido.Completar) => EstadoPedido.Completado,
            (EstadoPedido.EnProceso or EstadoPedido.Enviado, AccionPedido.Cancelar) => EstadoPedido.Cancelado,
            _ => null,
        };
        if (siguiente is not { } nuevo) return VentasErrores.TransicionInvalida(Estado, accion);
        var anterior = Estado;
        Estado = nuevo;
        Registrar(new PedidoCambioDeEstado(this, anterior, nuevo));
        return Result.Exito();
    }

    /// <summary>Solo un pedido que todavía no se entregó tiene mercadería «apartada» que devolver al cancelar.</summary>
    public bool DevuelveStockAlCancelar => Estado is EstadoPedido.EnProceso or EstadoPedido.Enviado;

    internal void AsignarId(int id) => PedidoId = id;
}

public sealed record LineaPedido(int ProductoId, decimal PrecioUnitario, int Cantidad)
{
    public decimal Subtotal => PrecioUnitario * Cantidad;
}

/// Eventos de DOMINIO: viven dentro de la célula. Application decide si se convierten en hormonas.
public sealed record PedidoRealizado(Pedido Pedido) : IEventoDominio;
public sealed record PedidoCambioDeEstado(Pedido Pedido, EstadoPedido Anterior, EstadoPedido Nuevo) : IEventoDominio;

public static class VentasErrores
{
    public static readonly Error CantidadInvalida = Error.Validacion("Pedido.CantidadInvalida", "La cantidad debe ser mayor que 0.");
    public static readonly Error SinLineas = Error.Validacion("Pedido.SinLineas", "Un pedido necesita al menos una obra.");
    public static readonly Error YaConfirmado = Error.Conflicto("Pedido.YaConfirmado", "El pedido ya fue confirmado.");
    public static Error ProductoRepetido(int id) => Error.Validacion("Pedido.ProductoRepetido", $"La obra {id} aparece dos veces.");
    public static Error NoEncontrado(int id) => Error.NoEncontrado("Pedido.NoEncontrado", $"No existe el pedido {id}.");
    public static Error TransicionInvalida(EstadoPedido estado, AccionPedido accion) =>
        Error.Conflicto("Pedido.TransicionInvalida", $"Un pedido «{Texto(estado)}» no se puede {accion.ToString().ToLowerInvariant()}.");

    /// <summary>El texto EXACTO que guarda la base (la conversión de EF usa este mismo mapa).</summary>
    public static string Texto(EstadoPedido e) => e switch
    {
        EstadoPedido.EnProceso => "En proceso",
        EstadoPedido.Enviado => "Enviado",
        EstadoPedido.Completado => "Completado",
        EstadoPedido.Cancelado => "Cancelado",
        _ => throw new ArgumentOutOfRangeException(nameof(e)),
    };

    public static EstadoPedido DesdeTexto(string texto) => texto switch
    {
        "En proceso" => EstadoPedido.EnProceso,
        "Enviado" => EstadoPedido.Enviado,
        "Completado" => EstadoPedido.Completado,
        "Cancelado" => EstadoPedido.Cancelado,
        _ => throw new ArgumentOutOfRangeException(nameof(texto), texto, "Estado de pedido desconocido."),
    };
}
