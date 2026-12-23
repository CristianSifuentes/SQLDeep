using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Musa.Persistencia;
using Musa.Ventas.Application;
using Musa.Ventas.Domain;

namespace Musa.Ventas.Infrastructure;

internal sealed class PedidoRepositoryEf(VentasDbContext db) : IPedidoRepository
{
    // ═══ PASO 9 · [INFRASTRUCTURE · célula Ventas] el adaptador guarda el pedido.
    // Un SaveChanges = una transacción: INSERT Pedidos (EF lee el ID con OUTPUT INSERTED) y los INSERT de las líneas.
    public async Task AgregarAsync(Pedido pedido, CancellationToken ct)
    {
        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync(ct);
    }

    public async Task<Pedido?> ObtenerAsync(int pedidoId, CancellationToken ct) => await db.Pedidos.FindAsync([pedidoId], ct);

    public Task GuardarAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

internal sealed class MantenimientoVentasEf(VentasDbContext db) : IMantenimientoVentas
{
    public async Task<ResultadoRecalculo> RecalcularTotalesAsync(bool simular, CancellationToken ct)
    {
        // La consulta del punto 1 del ejercicio: Total <> SUM(Cantidad * PrecioUnitario) de su detalle.
        var descuadrados = db.Pedidos.Where(p => p.Lineas.Any() && p.Total != p.Lineas.Sum(l => l.Cantidad * l.PrecioUnitario));
        var detectados = await descuadrados.Select(p => new TotalDescuadrado(p.PedidoId, p.Total, p.Lineas.Sum(l => l.Cantidad * l.PrecioUnitario)))
                                           .ToListAsync(ct);
        if (simular || detectados.Count == 0) return new ResultadoRecalculo(detectados, 0, simular);

        // El punto 3: UN UPDATE con una subconsulta; el WHERE evita reescribir las filas que ya están bien.
        var corregidos = await descuadrados.ExecuteUpdateAsync(s => s.SetProperty(p => p.Total, p => p.Lineas.Sum(l => l.Cantidad * l.PrecioUnitario)), ct);
        return new ResultadoRecalculo(detectados, corregidos, false);
    }

    public Task<ResultadoPurga> PurgarCanceladosAsync(bool simular, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Hijos primero (DetallePedidos), padre después (Pedidos): al revés, la FK lo impide.
            var detalles = await db.Lineas.Where(l => db.Pedidos.Any(p => p.PedidoId == EF.Property<int>(l, "PedidoId") && p.Estado == EstadoPedido.Cancelado))
                                          .ExecuteDeleteAsync(ct);
            var borrados = await db.Pedidos.Where(p => p.Estado == EstadoPedido.Cancelado).ExecuteDeleteAsync(ct);
            var restantes = await db.Pedidos.CountAsync(ct);
            if (simular) await tx.RollbackAsync(ct);   // la práctica del ejercicio: mirar el resultado y deshacer
            else await tx.CommitAsync(ct);
            return new ResultadoPurga(detalles, borrados, restantes, simular);
        });
}

/// <summary>Sin base: los pedidos viven en un diccionario (se pierden al reiniciar).</summary>
internal sealed class PedidoRepositoryEnMemoria : IPedidoRepository, IMantenimientoVentas
{
    private static int _ultimoId = 200;   // la base Musa ya tiene 200 pedidos
    private readonly Dictionary<int, Pedido> _pedidos = [];
    private readonly Lock _cerrojo = new();

    // Pedido.AsignarId es internal: solo esta capa puede, gracias a InternalsVisibleTo.
    public Task AgregarAsync(Pedido pedido, CancellationToken ct)
    {
        pedido.AsignarId(Interlocked.Increment(ref _ultimoId));
        lock (_cerrojo) _pedidos.Add(pedido.PedidoId, pedido);
        return Task.CompletedTask;
    }

    public Task<Pedido?> ObtenerAsync(int pedidoId, CancellationToken ct)
    {
        lock (_cerrojo) return Task.FromResult(_pedidos.GetValueOrDefault(pedidoId));
    }

    public Task GuardarAsync(CancellationToken ct) => Task.CompletedTask;

    public Task<ResultadoRecalculo> RecalcularTotalesAsync(bool simular, CancellationToken ct) =>
        Task.FromResult(new ResultadoRecalculo([], 0, simular));   // el ADN mantiene Total sincronizado: nunca se descuadra

    public Task<ResultadoPurga> PurgarCanceladosAsync(bool simular, CancellationToken ct)
    {
        lock (_cerrojo)
        {
            var cancelados = _pedidos.Values.Where(p => p.Estado == EstadoPedido.Cancelado).ToList();
            if (!simular) foreach (var p in cancelados) _pedidos.Remove(p.PedidoId);
            return Task.FromResult(new ResultadoPurga(cancelados.Sum(p => p.Lineas.Count), cancelados.Count,
                                                      _pedidos.Count, simular));
        }
    }
}

public static class VentasModule
{
    public static IServiceCollection AddVentasModule(this IServiceCollection services, IConfiguration configuracion)
    {
        var cadena = CadenaMusa.Resolver(configuracion);
        services.AddVentasApplication();
        services.AddDbContext<VentasDbContext>(o => o.UsarMusa(cadena));
        if (cadena is null)
        {
            services.AddSingleton<PedidoRepositoryEnMemoria>();
            services.AddSingleton<IPedidoRepository>(sp => sp.GetRequiredService<PedidoRepositoryEnMemoria>());
            services.AddSingleton<IMantenimientoVentas>(sp => sp.GetRequiredService<PedidoRepositoryEnMemoria>());
        }
        else
        {
            services.AddScoped<IPedidoRepository, PedidoRepositoryEf>();
            services.AddScoped<IMantenimientoVentas, MantenimientoVentasEf>();
        }
        return services;
    }
}
