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
    // ═══ PASO 2 de 14 · [Application · célula Ventas]
    // Empieza el caso de uso. Crea un Pedido vacío en memoria (todavía sin ID).
    public async Task<Result<PedidoCreadoDto>> ManejarAsync(CrearPedidoCommand cmd, CancellationToken ct)
    {
        var pedido = Pedido.Iniciar(cmd.ClienteId);

        foreach (var linea in cmd.Lineas)
        {
            // ═══ PASO 3 de 14 · [Application Ventas → MEMBRANA de Catálogo] (Kay)
            // Mensaje a otra célula: pido la obra por ICatalogoApi; no leo la tabla Productos.
            // Aquí se ejecuta TODO el flujo de Catálogo (CatalogoApi → repositorio → Obra).
            var obra = await catalogo.ObtenerObraAsync(linea.ProductoId, ct);

            // ═══ PASO 4 de 14 · [Application Ventas]
            // ¿Catálogo dijo que no? (404 no existe / 409 retirada) → reenvío su Error tal cual.
            if (!obra.EsExito) return obra.Error!;

            // ═══ PASO 5 de 14 · [Application Ventas → DOMAIN Ventas] (Clean)
            // La regla la decide el dominio, no el handler: ver Pedido.AgregarLinea.
            var agregada = pedido.AgregarLinea(obra.Valor.ProductoId, obra.Valor.Precio, linea.Cantidad);

            // ═══ PASO 6 de 14 · [Application Ventas]
            // ¿El ADN aceptó la línea? Si no (cantidad ≤ 0, obra repetida) → 400.
            if (!agregada.EsExito) return agregada.Error!;
        }

        // ═══ PASO 7 de 14 · [Application Ventas → DOMAIN Ventas]
        // Confirmar: valida que haya líneas y registra el evento de dominio PedidoRealizado.
        var confirmado = pedido.Confirmar();
        if (!confirmado.EsExito) return confirmado.Error!;

        // ═══ PASO 9 de 14 · [Application Ventas → INFRASTRUCTURE Ventas]
        // Guarda por el puerto IPedidoRepository; el adaptador asigna el ID (201, 202…).
        await pedidos.AgregarAsync(pedido, ct);

        // ═══ PASO 10 de 14 · [Application Ventas] traducción en la membrana (Kay + Clean)
        await LiberarHormonasAsync(pedido, ct);

        // Vuelve al organismo → PASO 12 en Musa.Api/Program.cs
        return new PedidoCreadoDto(pedido.PedidoId, pedido.Total);
    }

    /// Traduce señales intracelulares (dominio) en hormonas (integración) que cruzan la membrana.
    private async Task LiberarHormonasAsync(Pedido pedido, CancellationToken ct)
    {
        // ═══ PASO 10 (detalle) · PedidoRealizado (interno, lleva la entidad)
        //     → PedidoCreado (público, solo datos simples, vive en Musa.Ventas.Contracts)
        foreach (var evento in pedido.EventosDominio)
        {
            if (evento is PedidoRealizado e)
            {
                var lineas = e.Pedido.Lineas.Select(l => new LineaVendida(l.ProductoId, l.Cantidad, l.PrecioUnitario)).ToList();

                // ═══ PASO 11 de 14 · [Application Ventas → MESSAGING] libera la hormona
                // Escribe en el bus (BusEnMemoria.PublicarAsync) y sigue SIN esperar a los receptores.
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
