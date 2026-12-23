using Microsoft.Extensions.DependencyInjection;
using Musa.Ventas.Application;
using Musa.Ventas.Domain;

namespace Musa.Ventas.Infrastructure;

internal sealed class PedidoRepositoryEnMemoria : IPedidoRepository
{
    private static int _ultimoId = 200;   // la base Musa ya tiene 200 pedidos
    private static readonly List<Pedido> Pedidos = [];

    // ═══ PASO 9 de 14 · [INFRASTRUCTURE · célula Ventas] el adaptador guarda el pedido
    // Asigna el ID (Pedido.AsignarId es internal: solo esta capa puede, gracias a InternalsVisibleTo).
    // Con EF Core aquí iría db.Pedidos.Add(pedido) + SaveChangesAsync.
    public Task AgregarAsync(Pedido pedido, CancellationToken ct)
    {
        pedido.AsignarId(Interlocked.Increment(ref _ultimoId));
        lock (Pedidos) Pedidos.Add(pedido);
        return Task.CompletedTask;
    }
}

public static class VentasModule
{
    public static IServiceCollection AddVentasModule(this IServiceCollection services) =>
        services.AddVentasApplication()
                .AddSingleton<IPedidoRepository, PedidoRepositoryEnMemoria>();
}
