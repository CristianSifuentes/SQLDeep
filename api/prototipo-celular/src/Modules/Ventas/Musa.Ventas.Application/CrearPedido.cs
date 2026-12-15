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
}

// Caso de uso = un mensaje (comando) + su handler, en el mismo archivo (estilo jasontaylor).
public sealed record CrearPedidoCommand(int ClienteId, IReadOnlyList<LineaSolicitada> Lineas);
public sealed record LineaSolicitada(int ProductoId, int Cantidad);
public sealed record PedidoCreadoDto(int PedidoId, decimal Total);

public sealed class CrearPedidoHandler(ICatalogoApi catalogo, IPedidoRepository pedidos, IBusEventos bus)
{
    public async Task<Result<PedidoCreadoDto>> ManejarAsync(CrearPedidoCommand cmd, CancellationToken ct)
    {
        var pedido = Pedido.Iniciar(cmd.ClienteId);

        foreach (var linea in cmd.Lineas)
        {
            // KAY: mensaje a otra célula. Pido por su membrana; no leo su tabla.
            var obra = await catalogo.ObtenerObraAsync(linea.ProductoId, ct);
            if (!obra.EsExito) return obra.Error!;

            // CLEAN: la regla la decide el dominio, no el handler.
            var agregada = pedido.AgregarLinea(obra.Valor.ProductoId, obra.Valor.Precio, linea.Cantidad);
            if (!agregada.EsExito) return agregada.Error!;
        }

        var confirmado = pedido.Confirmar();
        if (!confirmado.EsExito) return confirmado.Error!;

        await pedidos.AgregarAsync(pedido, ct);
        await LiberarHormonasAsync(pedido, ct);

        return new PedidoCreadoDto(pedido.PedidoId, pedido.Total);
    }

    /// Traduce señales intracelulares (dominio) en hormonas (integración) que cruzan la membrana.
    private async Task LiberarHormonasAsync(Pedido pedido, CancellationToken ct)
    {
        foreach (var evento in pedido.EventosDominio)
        {
            if (evento is PedidoRealizado e)
            {
                var lineas = e.Pedido.Lineas.Select(l => new LineaVendida(l.ProductoId, l.Cantidad, l.PrecioUnitario)).ToList();
                await bus.PublicarAsync(new PedidoCreado(e.Pedido.PedidoId, e.Pedido.ClienteId, e.Pedido.Total, lineas), ct);
            }
        }
        pedido.LimpiarEventos();
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddVentasApplication(this IServiceCollection services) =>
        services.AddScoped<CrearPedidoHandler>();
}
