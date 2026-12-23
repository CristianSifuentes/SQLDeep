using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Musa.Persistencia;
using Musa.Ribosoma;

namespace Musa.Clientes;

// ═══ La célula CLIENTES es dueña de 2 tablas: quiénes compran (Clientes) y cómo se los clasifica (TiposCliente).
// Del país solo guarda el PaisId: el país es de la célula Organización (una referencia por ID, nunca por objeto).

public sealed class TipoCliente
{
    public int TipoClienteId { get; set; }
    public string NombreTipo { get; set; } = "";
    public string? Descripcion { get; set; }
}

public sealed partial class Cliente : IValidable
{
    public int ClienteId { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Telefono { get; set; }
    public int PaisId { get; set; }
    public string Ciudad { get; set; } = "";
    public int TipoClienteId { get; set; }
    public DateOnly FechaRegistro { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public bool Activo { get; set; } = true;

    public IEnumerable<(string, string)> Validar()
    {
        if (!CorreoValido().IsMatch(Email)) yield return (nameof(Email), "No es un correo válido.");
        if (Telefono is { Length: > 0 } t && !TelefonoValido().IsMatch(t)) yield return (nameof(Telefono), "Solo dígitos, espacios, guiones y un + inicial.");
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase)]
    private static partial Regex CorreoValido();

    [GeneratedRegex(@"^\+?[0-9 \-]{6,20}$")]
    private static partial Regex TelefonoValido();
}

public sealed class ClientesDbContext(DbContextOptions<ClientesDbContext> opciones) : DbContext(opciones)
{
    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<TipoCliente>().ToTable("TiposCliente");
        modelo.Entity<Cliente>().ToTable("Clientes");
        modelo.Entity<TipoCliente>().Property(t => t.NombreTipo).HasMaxLength(30);
        modelo.Entity<TipoCliente>().Property(t => t.Descripcion).HasMaxLength(255);
        modelo.Entity<Cliente>().Property(c => c.Nombre).HasMaxLength(60);
        modelo.Entity<Cliente>().Property(c => c.Apellido).HasMaxLength(60);
        modelo.Entity<Cliente>().Property(c => c.Email).HasMaxLength(120);
        modelo.Entity<Cliente>().Property(c => c.Telefono).HasMaxLength(20).IsUnicode(false);
        modelo.Entity<Cliente>().Property(c => c.Ciudad).HasMaxLength(60);
        modelo.ConIdsEnMayusculas();
    }
}

public static class ClientesModule
{
    public static IServiceCollection AddClientes(this IServiceCollection services, IConfiguration configuracion) =>
        services.AddDbContext<ClientesDbContext>(o => o.UsarMusa(CadenaMusa.Resolver(configuracion)));

    public static IEndpointRouteBuilder MapClientes(this IEndpointRouteBuilder app)
    {
        app.MapRibosoma<ClientesDbContext, TipoCliente>("Clientes", "tipos");
        app.MapRibosoma<ClientesDbContext, Cliente>("Clientes", "clientes");
        return app;
    }
}
