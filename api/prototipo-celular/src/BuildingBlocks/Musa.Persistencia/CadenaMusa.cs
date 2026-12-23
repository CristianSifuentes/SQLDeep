using Microsoft.Extensions.Configuration;

namespace Musa.Persistencia;

/// <summary>De dónde sale la cadena de conexión: ConnectionStrings:Musa o la variable MUSA_CONN. Nunca del código.</summary>
public static class CadenaMusa
{
    public static string? Resolver(IConfiguration configuracion) =>
        configuracion.GetConnectionString("Musa") ?? Environment.GetEnvironmentVariable("MUSA_CONN");
}
