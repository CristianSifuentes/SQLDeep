using Microsoft.Extensions.DependencyInjection;
using Musa.Catalogo.Application;
using Musa.Catalogo.Domain;

namespace Musa.Catalogo.Infrastructure;

/// Adaptador en memoria. En la API real se reemplaza por EF Core sin tocar Application ni Domain.
internal sealed class ObraRepositoryEnMemoria : IObraRepository
{
    private static readonly Dictionary<int, Obra> Obras = Sembrar();

    public Task<Obra?> ObtenerAsync(int productoId, CancellationToken ct) =>
        Task.FromResult(Obras.GetValueOrDefault(productoId));

    private static Dictionary<int, Obra> Sembrar()
    {
        // Mismos IDs y precios que la base Musa.
        var obras = new[]
        {
            Obra.Crear(1, "Óleo Atardecer en los Andes", 2299.99m).Valor,
            Obra.Crear(21, "Óleos Profesionales 6 Colores", 14.99m).Valor,
            Obra.Crear(29, "La Historia del Arte - Gombrich", 42.99m).Valor,
        }.ToDictionary(o => o.ProductoId);
        obras[29].Retirar();   // para probar "ya no está a la venta"
        return obras;
    }
}

public static class CatalogoModule
{
    /// Una sola llamada registra la célula completa (organelos + adaptadores).
    public static IServiceCollection AddCatalogoModule(this IServiceCollection services) =>
        services.AddCatalogoApplication()
                .AddSingleton<IObraRepository, ObraRepositoryEnMemoria>();
}
