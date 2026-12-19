using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Aplicacion;

public sealed record SolicitudPedido(int ClienteId, int SucursalId, int EmpleadoId,
                                     IReadOnlyList<(int ProductoId, int Cantidad)> Lineas,
                                     int? SubdivisionEnvioId = null); // dirección de envío, si el cliente la da

/// <summary>
/// Caso de uso "crear y enviar un pedido". Orquesta, no calcula:
///   - las reglas del pedido viven en Pedido (la célula),
///   - el descuento en CalculadoraDescuentos,
///   - guardar en IRepositorioPedidos,
///   - avisar a otros en IBusDeEventos.
/// Depende SOLO de abstracciones (inversión de dependencias): no sabe si el catálogo
/// es memoria o SQL Server, ni quién escucha sus eventos.
/// </summary>
public sealed class ServicioPedidos(
    ILectorCatalogo catalogo,
    IRepositorioPedidos repositorio,
    CalculadoraDescuentos descuentos,
    IBusDeEventos bus,
    ILectorGeografia geografia,
    TimeProvider reloj)
{
    public async Task<Resultado<Pedido>> CrearAsync(SolicitudPedido solicitud, CancellationToken ct = default)
    {
        // Dos lecturas independientes de E/S → en paralelo, sin bloquear hilos.
        var clientesTarea = catalogo.ClientesAsync(ct);
        var productosTarea = catalogo.ProductosAsync(ct);
        await Task.WhenAll(clientesTarea, productosTarea);

        var cliente = clientesTarea.Result.FirstOrDefault(c => c.ClienteId == solicitud.ClienteId); // .Result es seguro: ya terminó
        if (cliente is null) return Resultado<Pedido>.Falla($"El cliente {solicitud.ClienteId} no existe.");

        // Envío explícito o, si no lo hay, la subdivisión de la ciudad del cliente. Se guarda como foto.
        var subdivisionEnvio = solicitud.SubdivisionEnvioId
                               ?? (await geografia.ResolverAsync(cliente.PaisId, cliente.Ciudad, ct))?.SubdivisionId;

        var pedido = new Pedido(repositorio.SiguienteId(), cliente.ClienteId, solicitud.SucursalId,
                                solicitud.EmpleadoId, reloj.GetLocalNow().DateTime, subdivisionEnvio);

        foreach (var (productoId, cantidad) in solicitud.Lineas)
        {
            var producto = productosTarea.Result.FirstOrDefault(p => p.ProductoId == productoId);
            if (producto is null) return Resultado<Pedido>.Falla($"El producto {productoId} no existe.");

            var r = pedido.AgregarLinea(producto, cantidad);
            if (!r.Exito) return Resultado<Pedido>.Falla(r.Error!);
        }

        var regla = descuentos.ReglaPara(cliente.TipoClienteId);
        var d = pedido.AplicarDescuento(regla.Calcular(pedido.Subtotal));
        if (!d.Exito) return Resultado<Pedido>.Falla(d.Error!);

        await repositorio.GuardarAsync(pedido, ct);
        await bus.PublicarAsync(new PedidoCreado(pedido.PedidoId, pedido.ClienteId, pedido.Total, pedido.SubdivisionEnvioId), ct);
        return Resultado<Pedido>.Ok(pedido);
    }

    public async Task<Resultado> EnviarAsync(int pedidoId, CancellationToken ct = default)
    {
        var pedido = repositorio.Obtener(pedidoId);
        if (pedido is null) return Resultado.Falla($"El pedido {pedidoId} no existe.");

        var r = pedido.Enviar();
        if (!r.Exito) return r;

        await repositorio.GuardarAsync(pedido, ct);
        await bus.PublicarAsync(new PedidoEnviado(pedido.PedidoId, pedido.ClienteId,
            [.. pedido.Lineas.Select(l => (l.ProductoId, l.Cantidad))]), ct);
        return Resultado.Ok();
    }
}
