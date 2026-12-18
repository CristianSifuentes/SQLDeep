using Microsoft.Extensions.DependencyInjection;
using Musa.Catalogo.Contracts;
using Musa.Catalogo.Domain;
using Musa.SharedKernel;

namespace Musa.Catalogo.Application;

/// Puerto: Application dice QUÉ necesita; Infrastructure decide CÓMO (D2: repositorio).
public interface IObraRepository
{
    Task<Obra?> ObtenerAsync(int productoId, CancellationToken ct);
}

/// La membrana se implementa en Application: traduce del ADN interno al DTO público.
internal sealed class CatalogoApi(IObraRepository obras) : ICatalogoApi
{
    public async Task<Result<ObraEnVenta>> ObtenerObraAsync(int productoId, CancellationToken ct)
    {
        var obra = await obras.ObtenerAsync(productoId, ct);
        if (obra is null) return CatalogoErrores.NoEncontrada(productoId);
        if (!obra.Activa) return CatalogoErrores.NoDisponible(productoId);
        return new ObraEnVenta(obra.ProductoId, obra.Nombre, obra.Precio.Valor);
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogoApplication(this IServiceCollection services) =>
        services.AddScoped<ICatalogoApi, CatalogoApi>();
}
