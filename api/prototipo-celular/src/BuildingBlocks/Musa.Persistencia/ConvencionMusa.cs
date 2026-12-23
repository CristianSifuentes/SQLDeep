using Microsoft.EntityFrameworkCore;

namespace Musa.Persistencia;

/// <summary>Las reglas de nombres de la base Musa, en un solo lugar para todos los DbContext de todas las células.</summary>
public static class ConvencionMusa
{
    /// <summary>
    /// En la base las columnas de id terminan en «ID» (PaisID); en C#, en «Id» (PaisId). Un recorrido por el MODELO
    /// (los metadatos que EF arma al arrancar) evita escribir HasColumnName en cada propiedad.
    /// </summary>
    public static ModelBuilder ConIdsEnMayusculas(this ModelBuilder modelo)
    {
        foreach (var entidad in modelo.Model.GetEntityTypes())
            foreach (var propiedad in entidad.GetProperties().Where(p => p.Name.EndsWith("Id", StringComparison.Ordinal)))
                propiedad.SetColumnName(propiedad.Name[..^2] + "ID");
        return modelo;
    }

    /// <summary>
    /// Las opciones comunes: SQL Server, reintentos ante fallas TRANSITORIAS (un corte de red, un deadlock elegido como
    /// víctima) y el electrocardiograma. Sin cadena no se reintenta: reintentar contra un servidor que no existe solo demora el error.
    /// </summary>
    public static DbContextOptionsBuilder UsarMusa(this DbContextOptionsBuilder opciones, string? cadena) =>
        opciones.UseSqlServer(cadena ?? "Server=sin-configurar;Database=Musa", sql => { if (cadena is not null) sql.EnableRetryOnFailure(3); })
                .AddInterceptors(Electrocardiograma.Interceptor);
}
