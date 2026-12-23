using Microsoft.EntityFrameworkCore;
using Musa.Persistencia;
using Musa.Ventas.Domain;

namespace Musa.Ventas.Infrastructure;

/// <summary>El citoplasma de Ventas: Pedidos y DetallePedidos. Del cliente, la sucursal y el empleado guarda solo el ID.</summary>
public sealed class VentasDbContext(DbContextOptions<VentasDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<LineaPedido> Lineas => Set<LineaPedido>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Pedido>(p =>
        {
            p.ToTable("Pedidos");
            p.HasKey(x => x.PedidoId);
            // El enum ↔ el texto de la base, con el MISMO mapa que usa el dominio.
            p.Property(x => x.Estado).HasConversion(e => VentasErrores.Texto(e), s => VentasErrores.DesdeTexto(s)).HasMaxLength(20);
            p.Property(x => x.Total).HasPrecision(12, 2);
            p.Property(x => x.FechaPedido).HasColumnType("datetime2(0)");
            p.Ignore(x => x.Confirmado);
            p.Ignore(x => x.EventosDominio);
            // Las líneas son parte del AGREGADO: EF las llena por el campo privado _lineas (afuera solo se ve IReadOnlyList).
            p.HasMany(x => x.Lineas).WithOne().HasForeignKey("PedidoId");
            p.Navigation(x => x.Lineas).HasField("_lineas").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        });
        modelo.Entity<LineaPedido>(l =>
        {
            l.ToTable("DetallePedidos");
            l.Property<int>("DetalleId");             // propiedad SOMBRA: existe en la tabla y en EF, no en la clase
            l.HasKey("DetalleId");
            l.Property(x => x.PrecioUnitario).HasPrecision(10, 2);
            l.Ignore(x => x.Subtotal);
        });
        modelo.ConIdsEnMayusculas();
    }
}
