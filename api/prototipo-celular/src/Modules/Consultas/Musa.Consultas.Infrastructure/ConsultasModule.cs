using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Musa.Consultas.Application;
using Musa.Persistencia;

namespace Musa.Consultas.Infrastructure;

public static class ConsultasModule
{
    /// <summary>
    /// Una sola llamada registra la célula Consultas. La cadena sale de ConnectionStrings:Musa o de la variable
    /// MUSA_CONN, nunca del código (la contraseña no se versiona). Sin cadena, la célula se registra igual y
    /// cada consulta falla con un mensaje claro: el resto del organismo (Catálogo, Ventas) sigue funcionando.
    /// </summary>
    public static IServiceCollection AddConsultasModule(this IServiceCollection services, IConfiguration configuracion)
    {
        var cadena = CadenaMusa.Resolver(configuracion);
        services.AddDbContext<MusaDbContext>(opciones =>
        {
            opciones.UseSqlServer(cadena ?? "Server=sin-configurar;Database=Musa")
                    // Sin seguimiento de cambios: nadie va a modificar lo que se lee (más rápido y menos memoria).
                    .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                    // El electrocardiograma: el Dynabook muestra el SQL que REALMENTE salió hacia la base.
                    .AddInterceptors(Electrocardiograma.Interceptor);
        });
        // El puerto apunta al mismo DbContext (Scoped: uno por petición HTTP).
        services.AddScoped<IMusaLectura>(sp => sp.GetRequiredService<MusaDbContext>());
        return services;
    }

    /// <summary>Para las pruebas y para scripts: un IMusaLectura con una cadena explícita, sin contenedor.</summary>
    public static IMusaLectura Crear(string cadena) =>
        new MusaDbContext(new DbContextOptionsBuilder<MusaDbContext>()
            .UseSqlServer(cadena)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options);
}
