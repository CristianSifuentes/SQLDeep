using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Musa.Catalogo.Application;
using Musa.Persistencia;

namespace Musa.Catalogo.Infrastructure;

public static class CatalogoModule
{
    /// <summary>
    /// Una sola llamada registra la célula completa. El ADAPTADOR se elige al arrancar: con cadena de conexión, EF Core
    /// sobre SQL Server; sin ella, en memoria. Application y Domain no cambian ni una línea: eso es un puerto.
    /// </summary>
    public static IServiceCollection AddCatalogoModule(this IServiceCollection services, IConfiguration configuracion)
    {
        var cadena = CadenaMusa.Resolver(configuracion);
        services.AddCatalogoApplication();
        services.AddDbContext<CatalogoDbContext>(o => o.UsarMusa(cadena));
        return cadena is null
            ? services.AddSingleton<IObraRepository, ObraRepositoryEnMemoria>()
            : services.AddScoped<IObraRepository, ObraRepositoryEf>();
    }
}
