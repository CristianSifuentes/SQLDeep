using Microsoft.EntityFrameworkCore;
using Musa.Catalogo.Domain;
using Musa.Persistencia;

namespace Musa.Catalogo.Infrastructure;

/// <summary>
/// El citoplasma de Catálogo: SOLO sus 2 tablas (Productos y Categorias). El dominio no sabe que existe: el mapeo
/// (Obra ↔ Productos, Precio ↔ DECIMAL(10,2), Activa ↔ Activo) vive aquí, no en atributos sobre la entidad.
/// </summary>
public sealed class CatalogoDbContext(DbContextOptions<CatalogoDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Obra> Obras => Set<Obra>();
    public DbSet<Categoria> Categorias => Set<Categoria>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Obra>(o =>
        {
            o.ToTable("Productos");
            o.HasKey(x => x.ProductoId);
            o.Property(x => x.Codigo).HasColumnName("CodigoProducto").HasMaxLength(20).IsUnicode(false);
            o.Property(x => x.Nombre).HasColumnName("NombreProducto").HasMaxLength(120);
            // VALUE OBJECT con conversión: en C# es un Precio (no puede ser negativo); en la base, un DECIMAL(10,2).
            o.Property(x => x.Precio).HasConversion(p => p.Valor, v => Precio.Crear(v).Valor).HasPrecision(10, 2);
            o.Property(x => x.Activa).HasColumnName("Activo");
            o.Ignore(x => x.EventosDominio);   // las señales intracelulares no se guardan: se traducen en hormonas
        });
        modelo.Entity<Categoria>(c =>
        {
            c.ToTable("Categorias");
            c.Property(x => x.NombreCategoria).HasMaxLength(60);
            c.Property(x => x.Descripcion).HasMaxLength(255);
        });
        modelo.ConIdsEnMayusculas();
    }
}
