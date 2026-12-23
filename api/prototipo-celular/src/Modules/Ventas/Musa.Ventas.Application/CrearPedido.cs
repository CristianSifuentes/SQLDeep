using Microsoft.Extensions.DependencyInjection;
using Musa.Catalogo.Contracts;
using Musa.Messaging;
using Musa.SharedKernel;
using Musa.Ventas.Contracts;
using Musa.Ventas.Domain;

namespace Musa.Ventas.Application;

public interface IPedidoRepository
{
    Task AgregarAsync(Pedido pedido, CancellationToken ct);
    Task<Pedido?> ObtenerAsync(int pedidoId, CancellationToken ct);
    Task GuardarAsync(CancellationToken ct);
}

// Caso de uso = un mensaje (comando) + su handler, en el mismo archivo (estilo jasontaylor).
public sealed record CrearPedidoCommand(int ClienteId, int SucursalId, int EmpleadoId, IReadOnlyList<LineaSolicitada> Lineas, string? Notas = null);
public sealed record LineaSolicitada(int ProductoId, int Cantidad);
public sealed record PedidoCreadoDto(int PedidoId, decimal Total, string Estado, IReadOnlyList<LineaVendida> Lineas);

/// <summary>
/// El ejercicio 70 (registrar un pedido en una transacción) y el 72 (descontar stock solo si alcanza) como un caso de uso
/// ENTRE DOS CÉLULAS. Ventas no puede abrir una transacción sobre la tabla Productos: no es suya (Kay). Así que el «todo o
/// nada» se arma con una SAGA de dos pasos: (1) Catálogo reserva el stock, atómico; (2) Ventas guarda el pedido. Si el
/// paso 2 falla, Ventas manda la COMPENSACIÓN (liberar el stock). El organismo vuelve a un estado consistente sin una
/// transacción distribuida.
/// </summary>
public sealed class CrearPedidoHandler(ICatalogoApi catalogo, IPedidoRepository pedidos, IBusEventos bus, TimeProvider reloj)
{
    // ═══ PASO 2 · [Application · célula Ventas] empieza el caso de uso
    public async Task<Result<PedidoCreadoDto>> ManejarAsync(CrearPedidoCommand cmd, CancellationToken ct)
    {
        // Antes de tocar el inventario, el ADN revisa la SOLICITUD (cantidades > 0, sin obras repetidas).
        var solicitud = Pedido.ValidarSolicitud([.. (cmd.Lineas ?? []).Select(l => (l.ProductoId, l.Cantidad))]);
        if (!solicitud.EsExito) return solicitud.Error!;

        // ═══ PASO 3 · [Application Ventas → MEMBRANA de Catálogo] (Kay)
        // Un mensaje a otra célula: «apártame estas obras». Ventas no lee ni escribe la tabla Productos.
        var aReservar = cmd.Lineas!.Select(l => new LineaAReservar(l.ProductoId, l.Cantidad)).ToList();
        var reserva = await catalogo.ReservarAsync(aReservar, ct);

        // ═══ PASO 5 · [Application Ventas] ¿Catálogo dijo que no? (no existe 404 · retirada 409 · sin stock 409)
        if (!reserva.EsExito) return reserva.Error!;

        try
        {
            // ═══ PASO 6 · [DOMAIN Ventas] el pedido nace con el precio que Catálogo garantizó AL RESERVAR (2FN)
            // TimeProvider (.NET 8+): el «ahora» es una dependencia; las pruebas pueden congelar el reloj.
            var pedido = Pedido.Iniciar(cmd.ClienteId, cmd.SucursalId, cmd.EmpleadoId, cmd.Notas, reloj.GetLocalNow().DateTime);
            foreach (var r in reserva.Valor)
            {
                var agregada = pedido.AgregarLinea(r.ProductoId, r.PrecioUnitario, r.Cantidad);
                if (!agregada.EsExito) throw new InvalidOperationException(agregada.Error!.Descripcion);   // ya validado: sería un bug
            }

            // ═══ PASO 7 · [DOMAIN Ventas] confirmar → señal intracelular PedidoRealizado
            var confirmado = pedido.Confirmar();
            if (!confirmado.EsExito) throw new InvalidOperationException(confirmado.Error!.Descripcion);

            // ═══ PASO 9 · [Application Ventas → INFRASTRUCTURE Ventas] guardar (INSERT Pedidos + INSERT DetallePedidos,
            // una transacción). Si el cliente, la sucursal o el empleado no existen, la FK lo rechaza aquí.
            await pedidos.AgregarAsync(pedido, ct);

            // ═══ PASO 10 · [Application Ventas] traducción en la membrana (Kay + Clean)
            await LiberarHormonasAsync(pedido, ct);

            // Vuelve al organismo → PASO 12 en Musa.Api/EndpointsCelulas.cs
            return new PedidoCreadoDto(pedido.PedidoId, pedido.Total, VentasErrores.Texto(pedido.Estado),
                                       [.. pedido.Lineas.Select(l => new LineaVendida(l.ProductoId, l.Cantidad, l.PrecioUnitario))]);
        }
        catch
        {
            // ═══ COMPENSACIÓN · el paso 2 de la saga falló: se devuelve el stock reservado en el paso 1.
            // CancellationToken.None A PROPÓSITO: si el cliente cerró la conexión, la compensación igual tiene que correr.
            await catalogo.LiberarAsync(aReservar, CancellationToken.None);
            throw;   // «throw;» (no «throw ex;») conserva el stack trace original; el sistema inmune lo traduce a ProblemDetails
        }
    }

    /// Traduce señales intracelulares (dominio) en hormonas (integración) que cruzan la membrana.
    private async Task LiberarHormonasAsync(Pedido pedido, CancellationToken ct)
    {
        foreach (var evento in pedido.EventosDominio)
        {
            if (evento is PedidoRealizado e)
            {
                var lineas = e.Pedido.Lineas.Select(l => new LineaVendida(l.ProductoId, l.Cantidad, l.PrecioUnitario)).ToList();
                // ═══ PASO 11 · [Application Ventas → MESSAGING] libera la hormona y sigue SIN esperar a los receptores.
                await bus.PublicarAsync(new PedidoCreado(e.Pedido.PedidoId, e.Pedido.ClienteId, e.Pedido.Total, lineas), ct);
            }
        }
        pedido.LimpiarEventos();
    }
}

public sealed record PedidoDto(int PedidoId, int ClienteId, int SucursalId, int EmpleadoId, DateTime FechaPedido, string Estado,
                               decimal Total, string? Notas, IReadOnlyList<LineaVendida> Lineas);

public sealed class ObtenerPedidoHandler(IPedidoRepository pedidos)
{
    public async Task<Result<PedidoDto>> ManejarAsync(int pedidoId, CancellationToken ct) =>
        await pedidos.ObtenerAsync(pedidoId, ct) is { } p
            ? new PedidoDto(p.PedidoId, p.ClienteId, p.SucursalId, p.EmpleadoId, p.FechaPedido, VentasErrores.Texto(p.Estado), p.Total, p.Notas,
                            [.. p.Lineas.Select(l => new LineaVendida(l.ProductoId, l.Cantidad, l.PrecioUnitario))])
            : VentasErrores.NoEncontrado(pedidoId);
}

/// <summary>Enviar, completar o cancelar. Cancelar un pedido no entregado DEVUELVE el stock (otra compensación).</summary>
public sealed class CambiarEstadoHandler(IPedidoRepository pedidos, ICatalogoApi catalogo, IBusEventos bus)
{
    public async Task<Result<PedidoDto>> ManejarAsync(int pedidoId, AccionPedido accion, CancellationToken ct)
    {
        if (await pedidos.ObtenerAsync(pedidoId, ct) is not { } pedido) return VentasErrores.NoEncontrado(pedidoId);
        var devolver = accion == AccionPedido.Cancelar && pedido.DevuelveStockAlCancelar;
        var r = pedido.Avanzar(accion);
        if (!r.EsExito) return r.Error!;
        await pedidos.GuardarAsync(ct);
        if (devolver)
            await catalogo.LiberarAsync([.. pedido.Lineas.Select(l => new LineaAReservar(l.ProductoId, l.Cantidad))], ct);

        foreach (var e in pedido.EventosDominio.OfType<PedidoCambioDeEstado>())
            await bus.PublicarAsync(new PedidoEstadoCambiado(pedido.PedidoId, pedido.ClienteId, VentasErrores.Texto(e.Anterior), VentasErrores.Texto(e.Nuevo)), ct);
        pedido.LimpiarEventos();

        return await new ObtenerPedidoHandler(pedidos).ManejarAsync(pedidoId, ct);
    }
}

// ═══ Mantenimiento: los ejercicios 77 y 78 como operaciones POR CONJUNTOS (un UPDATE / un DELETE, no un bucle). ═══
public sealed record TotalDescuadrado(int PedidoId, decimal Total, decimal Calculado);
public sealed record ResultadoRecalculo(IReadOnlyList<TotalDescuadrado> Detectados, int Corregidos, bool Simulado);
public sealed record ResultadoPurga(int DetallesBorrados, int PedidosBorrados, int PedidosRestantes, bool Simulado);

public interface IMantenimientoVentas
{
    /// <summary>Ejercicio 77: detectar los pedidos cuyo Total no coincide con su detalle y corregirlos con UN UPDATE.</summary>
    Task<ResultadoRecalculo> RecalcularTotalesAsync(bool simular, CancellationToken ct);

    /// <summary>Ejercicio 78: borrar los cancelados respetando las FK (hijos primero), en una transacción.</summary>
    Task<ResultadoPurga> PurgarCanceladosAsync(bool simular, CancellationToken ct);
}

public static class DependencyInjection
{
    public static IServiceCollection AddVentasApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        return services.AddScoped<CrearPedidoHandler>()
                       .AddScoped<ObtenerPedidoHandler>()
                       .AddScoped<CambiarEstadoHandler>();
    }
}
