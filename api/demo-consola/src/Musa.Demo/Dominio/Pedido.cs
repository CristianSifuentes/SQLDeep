namespace Musa.Demo.Dominio;

public enum EstadoPedido { EnProceso, Enviado, Completado, Cancelado }

/// <summary>
/// Una fila de DetallePedidos. Guarda el PrecioUnitario del momento (no el Precio actual).
/// Escena 14: la línea es de una VARIANTE. Descripcion es la foto de la variante vendida;
/// ProductoId se conserva a propósito para que "ventas por producto" no necesite un join.
/// Escena 17: VendedorId es foto de quién vendió la línea (opcional y al final: las de siempre son de Musa).
/// Escena 18: EjemplarId dice QUÉ unidad física se vendió (nulo en las líneas fungibles de siempre).
/// Escena 23: NegociacionId dice de qué acuerdo salió el precio (nulo = precio de lista, el caso de siempre).
/// </summary>
public sealed record DetallePedido(int ProductoId, int VarianteId, string Descripcion, int Cantidad, decimal PrecioUnitario,
                                   int VendedorId = Vendedor.MusaId, int? EjemplarId = null, int? NegociacionId = null)
{
    public decimal Subtotal => Cantidad * PrecioUnitario;
}

public sealed class EstadoCambiadoEventArgs(EstadoPedido anterior, EstadoPedido nuevo) : EventArgs
{
    public EstadoPedido Anterior { get; } = anterior;
    public EstadoPedido Nuevo { get; } = nuevo;
}

/// <summary>
/// La célula de Musa (Alan Kay). El estado vive detrás de la membrana:
/// nadie escribe Estado, Descuento ni las líneas directamente; solo se envían mensajes
/// (AgregarLinea, AplicarDescuento, Enviar, Completar, Cancelar) y la célula decide.
/// </summary>
public sealed class Pedido(int pedidoId, int clienteId, int? sucursalId, int? empleadoId, DateTime fechaPedido,
                          int? subdivisionEnvioId = null, string moneda = Dinero.MonedaBase)
{
    /// <summary>
    /// Escena 21 · cierra R16. Un pedido de MOSTRADOR (los de siempre) tiene sucursal y empleado; uno EN LÍNEA no tiene ninguno.
    /// Tener uno sin el otro es un error de programación, como el CHECK que lo prohibiría en la base.
    /// </summary>
    public static Pedido EnLinea(int pedidoId, int clienteId, DateTime fechaPedido, int? subdivisionEnvioId = null,
                                 string moneda = Dinero.MonedaBase) =>
        new(pedidoId, clienteId, null, null, fechaPedido, subdivisionEnvioId, moneda);

    private readonly List<DetallePedido> _lineas = [];
    private readonly Dictionary<int, EstadoPedido> _estadoSub = []; // escena 25: el estado de cada vendedor (R17)

    public int PedidoId { get; } = pedidoId;
    public int ClienteId { get; } = clienteId;
    public int? SucursalId { get; } = (sucursalId is null) == (empleadoId is null)
        ? sucursalId
        : throw new ArgumentException("Un pedido lleva sucursal Y empleado (mostrador) o ninguno de los dos (en línea).");
    public int? EmpleadoId { get; } = empleadoId;
    public bool EsDeMostrador => SucursalId is not null;
    public DateTime FechaPedido { get; } = fechaPedido;

    /// <summary>
    /// Foto de dónde se entrega, tomada al crear el pedido (como PrecioUnitario en el Ej. 39).
    /// Si el cliente se muda después, la venta histórica NO se mueve con él.
    /// </summary>
    public int? SubdivisionEnvioId { get; } = subdivisionEnvioId;

    /// <summary>
    /// Escena 16 · la moneda del pedido es una foto, como el precio: se fija al crearlo y todas sus líneas la comparten.
    /// Opcional y al final del constructor: los pedidos de siempre quedan en la moneda base.
    /// </summary>
    public string Moneda { get; } = new Dinero(0m, moneda).Moneda; // valida el código ISO al nacer

    public EstadoPedido Estado { get; private set; } = EstadoPedido.EnProceso;
    public decimal Descuento { get; private set; }
    public IReadOnlyList<DetallePedido> Lineas => _lineas.AsReadOnly();
    public decimal Subtotal => _lineas.Sum(l => l.Subtotal);
    public decimal Total => Subtotal - Descuento;
    public Dinero SubtotalConMoneda => new(Subtotal, Moneda);
    public Dinero TotalConMoneda => new(Total, Moneda);

    /// <summary>Escena 17: el pedido visto por vendedor. Hoy siempre hay uno solo: el de Musa.
    /// Escena 25: cada sub-pedido lleva su propio estado; el del pedido es la suma de los suyos.</summary>
    public IReadOnlyList<SubPedido> SubPedidos =>
        [.. _lineas.GroupBy(l => l.VendedorId).OrderBy(g => g.Key)
                   .Select(g => new SubPedido(g.Key, g.ToList(), new Dinero(g.Sum(l => l.Subtotal), Moneda),
                                              _estadoSub.GetValueOrDefault(g.Key, EstadoPedido.EnProceso)))];

    /// <summary>Ya salió la parte de algún vendedor, pero no todas: el pedido sigue EnProceso y ya no admite cambios.</summary>
    public bool EnviadoEnParte => Estado == EstadoPedido.EnProceso && _estadoSub.Values.Any(e => e == EstadoPedido.Enviado);

    /// <summary>Lo único que un vendedor puede ver del pedido: su parte. Nunca las líneas de otro vendedor.</summary>
    public SubPedido? SubPedidoDe(int vendedorId) => SubPedidos.FirstOrDefault(s => s.VendedorId == vendedorId);

    /// <summary>Hormona local: avisa a quien esté suscrito, sin saber quién es.</summary>
    public event EventHandler<EstadoCambiadoEventArgs>? EstadoCambiado;

    /// <summary>El mensaje de siempre. La membrana lo traduce a la variante única: quien lo envía no cambia.</summary>
    public Resultado AgregarLinea(Producto producto, int cantidad) => AgregarLinea(Variante.Unica(producto), cantidad);

    public Resultado AgregarLinea(Variante variante, int cantidad)
    {
        if (Cerrado() is { } cerrado) return cerrado;
        if (cantidad <= 0)
            return Resultado.Falla($"Cantidad inválida ({cantidad}) para «{variante.NombreProducto}».");
        if (variante.PorEjemplar)
            return Resultado.Falla($"«{variante.Descripcion}» se vende por ejemplar: cada unidad es una obra distinta (AgregarEjemplar).");
        if (MonedaDistinta(variante) is { } distinta) return distinta;

        // Antes se juntaba por ProductoId: el A4 y el A3 del mismo bloc habrían sido UNA línea.
        var i = _lineas.FindIndex(l => l.VarianteId == variante.VarianteId && l.EjemplarId is null && l.NegociacionId is null);
        if (i >= 0)
            _lineas[i] = _lineas[i] with { Cantidad = _lineas[i].Cantidad + cantidad };
        else
            _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId, variante.Descripcion,
                                          cantidad, variante.Precio, variante.VendedorId));
        return Resultado.Ok();
    }

    /// <summary>
    /// Escena 18 · un ejemplar concreto: siempre una línea propia, cantidad 1, nunca dos veces el mismo.
    /// Que nadie MÁS lo tenga no lo puede saber el pedido: eso lo garantiza la reserva (ServicioEjemplares).
    /// </summary>
    public Resultado AgregarEjemplar(Variante variante, Ejemplar ejemplar)
    {
        if (Cerrado() is { } cerrado) return cerrado;
        if (!variante.PorEjemplar)
            return Resultado.Falla($"«{variante.Descripcion}» no se vende por ejemplar: usa AgregarLinea.");
        if (ejemplar.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} no es de «{variante.Descripcion}».");
        if (MonedaDistinta(variante) is { } distinta) return distinta;
        if (_lineas.Any(l => l.EjemplarId == ejemplar.EjemplarId))
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} ya está en este pedido.");

        _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId, $"{variante.Descripcion} · {ejemplar.Numeracion}",
                                      1, variante.Precio, variante.VendedorId, ejemplar.EjemplarId));
        return Resultado.Ok();
    }

    /// <summary>
    /// Escena 23 · una línea a precio NEGOCIADO. La membrana exige que el acuerdo sea de este cliente, de esta variante,
    /// que no haya vencido y que no se use dos veces en el pedido. El precio acordado queda como foto en PrecioUnitario,
    /// así que la comisión (escena 17) y el total se calculan sobre él sin cambiar nada más.
    /// </summary>
    public Resultado AgregarAcordado(Variante variante, AcuerdoDePrecio acuerdo, DateTimeOffset ahora)
    {
        if (Cerrado() is { } cerrado) return cerrado;
        if (acuerdo.ClienteId != ClienteId)
            return Resultado.Falla("Ese precio se acordó con otro cliente.");
        if (acuerdo.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El acuerdo no es para «{variante.Descripcion}».");
        if (ahora >= acuerdo.Vence)
            return Resultado.Falla("El precio acordado ya venció.");
        if (variante.PorEjemplar)
            return Resultado.Falla("Un ejemplar negociado entra junto con su reserva: AgregarEjemplarAcordado (escena 31).");
        if (MonedaDistinta(variante) is { } distinta) return distinta;
        if (acuerdo.Precio.Moneda != Moneda || acuerdo.Precio.Monto <= 0 || acuerdo.Precio.Monto > variante.Precio)
            return Resultado.Falla("El precio acordado no es válido para esta variante.");
        if (_lineas.Any(l => l.NegociacionId == acuerdo.NegociacionId))
            return Resultado.Falla("Ese acuerdo ya se usó en este pedido.");

        _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId, $"{variante.Descripcion} · precio acordado",
                                      1, acuerdo.Precio.Monto, variante.VendedorId, NegociacionId: acuerdo.NegociacionId));
        return Resultado.Ok();
    }

    private Resultado? Cerrado() =>
        Estado != EstadoPedido.EnProceso ? Resultado.Falla($"El pedido ya está {Estado}: no acepta más líneas.")
        : EnviadoEnParte ? Resultado.Falla("Ya salió parte del pedido: no acepta más líneas.")
        : null;

    /// <summary>
    /// Escena 31 · una pieza ÚNICA a precio acordado: lo de AgregarEjemplar (un ejemplar concreto, cantidad 1, nunca dos
    /// veces) más lo de AgregarAcordado (este cliente, esta variante, vigente, en la moneda, sin pasar la lista, una vez).
    /// Que nadie más tenga la obra lo garantiza la reserva (ServicioPiezaNegociada), no el pedido.
    /// </summary>
    public Resultado AgregarEjemplarAcordado(Variante variante, Ejemplar ejemplar, AcuerdoDePrecio acuerdo, DateTimeOffset ahora)
    {
        if (Cerrado() is { } cerrado) return cerrado;
        if (!variante.PorEjemplar)
            return Resultado.Falla($"«{variante.Descripcion}» no se vende por ejemplar: usa AgregarAcordado.");
        if (ejemplar.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} no es de «{variante.Descripcion}».");
        if (acuerdo.ClienteId != ClienteId)
            return Resultado.Falla("Ese precio se acordó con otro cliente.");
        if (acuerdo.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El acuerdo no es para «{variante.Descripcion}».");
        if (ahora >= acuerdo.Vence)
            return Resultado.Falla("El precio acordado ya venció.");
        if (MonedaDistinta(variante) is { } distinta) return distinta;
        if (acuerdo.Precio.Moneda != Moneda || acuerdo.Precio.Monto <= 0 || acuerdo.Precio.Monto > variante.Precio)
            return Resultado.Falla("El precio acordado no es válido para esta variante.");
        if (_lineas.Any(l => l.EjemplarId == ejemplar.EjemplarId))
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} ya está en este pedido.");
        if (_lineas.Any(l => l.NegociacionId == acuerdo.NegociacionId))
            return Resultado.Falla("Ese acuerdo ya se usó en este pedido.");

        _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId,
                                      $"{variante.Descripcion} · {ejemplar.Numeracion} · precio acordado", 1, acuerdo.Precio.Monto,
                                      variante.VendedorId, ejemplar.EjemplarId, acuerdo.NegociacionId));
        return Resultado.Ok();
    }

    private Resultado? MonedaDistinta(Variante variante) => variante.Moneda == Moneda
        ? null
        : Resultado.Falla($"«{variante.Descripcion}» está en {variante.Moneda} y el pedido en {Moneda}: "
                          + "no se mezclan monedas sin un tipo de cambio.");

    public Resultado AplicarDescuento(decimal monto)
    {
        if (Estado != EstadoPedido.EnProceso || EnviadoEnParte)
            return Resultado.Falla("Solo se descuenta un pedido en proceso.");
        if (monto < 0 || monto > Subtotal)
            return Resultado.Falla($"Descuento ${monto:N2} fuera de rango (0 – ${Subtotal:N2}).");
        Descuento = monto;
        return Resultado.Ok();
    }

    /// <summary>El mensaje de siempre: envía lo que falte, de todos los vendedores a la vez. Con un solo vendedor es lo de antes.</summary>
    public Resultado Enviar()
    {
        if (_lineas.Count == 0) return Resultado.Falla("Un pedido sin líneas no se puede enviar.");
        if (Estado != EstadoPedido.EnProceso)
            return Resultado.Falla($"Solo un pedido {EstadoPedido.EnProceso} pasa a {EstadoPedido.Enviado} (este está {Estado}).");
        foreach (var sub in SubPedidos.Where(s => s.Estado == EstadoPedido.EnProceso))
            _estadoSub[sub.VendedorId] = EstadoPedido.Enviado;
        CambiarA(EstadoPedido.Enviado);
        return Resultado.Ok();
    }

    /// <summary>
    /// Escena 25 · cierra R17. Cada vendedor despacha SU parte cuando la tiene lista. El pedido pasa a Enviado (y la hormona
    /// de siempre puede salir) solo cuando salió la última parte: lo que significaba "Enviado" no cambia.
    /// </summary>
    public Resultado EnviarSubPedido(int vendedorId)
    {
        if (Estado != EstadoPedido.EnProceso) return Resultado.Falla($"El pedido ya está {Estado}.");
        if (SubPedidoDe(vendedorId) is not { } sub) return Resultado.Falla($"El pedido no tiene nada del vendedor #{vendedorId}.");
        if (sub.Estado != EstadoPedido.EnProceso) return Resultado.Falla($"La parte del vendedor #{vendedorId} ya está {sub.Estado}.");

        _estadoSub[vendedorId] = EstadoPedido.Enviado;
        if (SubPedidos.All(s => s.Estado == EstadoPedido.Enviado)) CambiarA(EstadoPedido.Enviado);
        return Resultado.Ok();
    }

    public Resultado Completar()
    {
        var r = Transicion(EstadoPedido.Enviado, EstadoPedido.Completado);
        if (r.Exito) MarcarTodos(EstadoPedido.Completado);
        return r;
    }

    public Resultado Cancelar()
    {
        if (Estado is EstadoPedido.Completado or EstadoPedido.Cancelado)
            return Resultado.Falla($"No se puede cancelar un pedido {Estado}.");
        if (EnviadoEnParte) // devolver una parte es un reembolso parcial: un movimiento nuevo, no borrar lo que salió (pendiente)
            return Resultado.Falla("Ya salió parte del pedido: no se cancela entero (reembolso parcial, pendiente).");
        MarcarTodos(EstadoPedido.Cancelado);
        CambiarA(EstadoPedido.Cancelado);
        return Resultado.Ok();
    }

    private void MarcarTodos(EstadoPedido estado)
    {
        foreach (var vendedorId in _lineas.Select(l => l.VendedorId).Distinct()) _estadoSub[vendedorId] = estado;
    }

    private Resultado Transicion(EstadoPedido desde, EstadoPedido hacia)
    {
        if (Estado != desde)
            return Resultado.Falla($"Solo un pedido {desde} pasa a {hacia} (este está {Estado}).");
        CambiarA(hacia);
        return Resultado.Ok();
    }

    private void CambiarA(EstadoPedido nuevo)
    {
        var anterior = Estado;
        Estado = nuevo;
        EstadoCambiado?.Invoke(this, new EstadoCambiadoEventArgs(anterior, nuevo));
    }
}
