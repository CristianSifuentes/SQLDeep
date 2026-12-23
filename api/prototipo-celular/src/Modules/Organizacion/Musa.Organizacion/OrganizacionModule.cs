using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Musa.Persistencia;
using Musa.Ribosoma;

namespace Musa.Organizacion;

// ═══ La célula ORGANIZACIÓN es dueña de 3 de las 9 tablas: dónde está Musa (Paises, Sucursales) y quién trabaja (Empleados).
// Kay: ninguna otra célula escribe en estas tablas. Clientes y Ventas guardan solo el ID (PaisId, SucursalId, EmpleadoId),
// y si apuntan a uno que no existe, la FK de la base lo rechaza y el sistema inmune lo traduce a un 409.

public sealed partial class Pais : IValidable
{
    public int PaisId { get; set; }
    public string CodigoPais { get; set; } = "";
    public string NombrePais { get; set; } = "";
    public string Continente { get; set; } = "";

    public IEnumerable<(string, string)> Validar()
    {
        if (!CodigoIso().IsMatch(CodigoPais)) yield return (nameof(CodigoPais), "Debe ser un código ISO de 2 letras mayúsculas (AR, MX…).");
    }

    [GeneratedRegex("^[A-Z]{2}$")]
    private static partial Regex CodigoIso();
}

public sealed class Sucursal
{
    public int SucursalId { get; set; }
    public string NombreSucursal { get; set; } = "";
    public string Ciudad { get; set; } = "";
    public int PaisId { get; set; }
    public string DireccionCompleta { get; set; } = "";
    public bool Activo { get; set; } = true;
}

public sealed partial class Empleado : IValidable
{
    public int EmpleadoId { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Email { get; set; } = "";
    public int SucursalId { get; set; }
    public DateOnly FechaIngreso { get; set; }
    public string Cargo { get; set; } = "";
    public bool Activo { get; set; } = true;

    public IEnumerable<(string, string)> Validar()
    {
        if (!Correo.Valido().IsMatch(Email)) yield return (nameof(Email), "No es un correo válido.");
        if (FechaIngreso > DateOnly.FromDateTime(DateTime.Today)) yield return (nameof(FechaIngreso), "No puede ser una fecha futura.");
    }
}

/// <summary>Un solo [GeneratedRegex] para el correo, compartido por las entidades de la célula.</summary>
internal static partial class Correo
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase)]
    public static partial Regex Valido();
}

/// <summary>El citoplasma de la célula: un DbContext que SOLO conoce sus 3 tablas (no ve Clientes ni Pedidos).</summary>
public sealed class OrganizacionDbContext(DbContextOptions<OrganizacionDbContext> opciones) : DbContext(opciones)
{
    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Pais>().ToTable("Paises");
        modelo.Entity<Sucursal>().ToTable("Sucursales");
        modelo.Entity<Empleado>().ToTable("Empleados");
        modelo.Entity<Pais>().Property(p => p.CodigoPais).HasMaxLength(2).IsFixedLength().IsUnicode(false);
        modelo.Entity<Pais>().Property(p => p.NombrePais).HasMaxLength(60);
        modelo.Entity<Pais>().Property(p => p.Continente).HasMaxLength(40);
        modelo.Entity<Sucursal>().Property(s => s.NombreSucursal).HasMaxLength(100);
        modelo.Entity<Sucursal>().Property(s => s.Ciudad).HasMaxLength(60);
        modelo.Entity<Sucursal>().Property(s => s.DireccionCompleta).HasMaxLength(200);
        modelo.Entity<Empleado>().Property(e => e.Nombre).HasMaxLength(60);
        modelo.Entity<Empleado>().Property(e => e.Apellido).HasMaxLength(60);
        modelo.Entity<Empleado>().Property(e => e.Email).HasMaxLength(120);
        modelo.Entity<Empleado>().Property(e => e.Cargo).HasMaxLength(60);
        modelo.ConIdsEnMayusculas();
    }
}

public static class OrganizacionModule
{
    public static IServiceCollection AddOrganizacion(this IServiceCollection services, IConfiguration configuracion) =>
        services.AddDbContext<OrganizacionDbContext>(o => o.UsarMusa(CadenaMusa.Resolver(configuracion)));

    public static IEndpointRouteBuilder MapOrganizacion(this IEndpointRouteBuilder app)
    {
        app.MapRibosoma<OrganizacionDbContext, Pais>("Organización", "paises");
        app.MapRibosoma<OrganizacionDbContext, Sucursal>("Organización", "sucursales");
        app.MapRibosoma<OrganizacionDbContext, Empleado>("Organización", "empleados");
        return app;
    }
}
