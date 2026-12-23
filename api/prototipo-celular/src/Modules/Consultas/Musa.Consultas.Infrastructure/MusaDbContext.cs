using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Musa.Consultas.Application;
using Musa.Consultas.Application.Modelo;

namespace Musa.Consultas.Infrastructure;

/// <summary>
/// EF Core sobre la base Musa EXISTENTE (D6: Database First a mano, sin migraciones; la fuente de verdad
/// del esquema es sqlserver/01_crear_tablas.sql). Es de SOLO LECTURA: Consultas no escribe nunca.
/// </summary>
internal sealed class MusaDbContext(DbContextOptions<MusaDbContext> opciones) : DbContext(opciones), IMusaLectura
{
    // La interfaz expone IQueryable; Set<T>() es el DbSet de cada tabla (un IQueryable con proveedor EF).
    public IQueryable<Pais> Paises => Set<Pais>();
    public IQueryable<Categoria> Categorias => Set<Categoria>();
    public IQueryable<TipoCliente> TiposCliente => Set<TipoCliente>();
    public IQueryable<Sucursal> Sucursales => Set<Sucursal>();
    public IQueryable<Empleado> Empleados => Set<Empleado>();
    public IQueryable<Cliente> Clientes => Set<Cliente>();
    public IQueryable<Producto> Productos => Set<Producto>();
    public IQueryable<Pedido> Pedidos => Set<Pedido>();
    public IQueryable<DetallePedido> DetallePedidos => Set<DetallePedido>();

    // SQL a mano: EF parametriza cada {valor} del FormattableString (nunca lo pega en el texto).
    public IQueryable<T> Sql<T>(FormattableString sql) => Database.SqlQuery<T>(sql);

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        // Tablas con su nombre real (en plural y en español, como en el script).
        modelo.Entity<Pais>().ToTable("Paises");
        modelo.Entity<Categoria>().ToTable("Categorias");
        modelo.Entity<TipoCliente>().ToTable("TiposCliente");
        modelo.Entity<Sucursal>().ToTable("Sucursales");
        modelo.Entity<Empleado>().ToTable("Empleados");
        modelo.Entity<Cliente>().ToTable("Clientes");
        modelo.Entity<Producto>().ToTable("Productos");
        modelo.Entity<Pedido>().ToTable("Pedidos");
        modelo.Entity<DetallePedido>().ToTable("DetallePedidos");

        // Claves: EF adivina «<Tipo>Id» (PaisId, PedidoId…). DetallePedidos rompe la convención (su clave es
        // DetalleID, no DetallePedidoID), así que se declara. Sin esto, EF no arranca: «requires a primary key».
        modelo.Entity<DetallePedido>().HasKey(d => d.DetalleId);

        // Tipos exactos de las columnas de dinero: DECIMAL(10,2) y DECIMAL(12,2).
        modelo.Entity<Producto>().Property(p => p.Precio).HasPrecision(10, 2);
        modelo.Entity<Pedido>().Property(p => p.Total).HasPrecision(12, 2);
        modelo.Entity<DetallePedido>().Property(d => d.PrecioUnitario).HasPrecision(10, 2);

        // Relaciones: las FK del script. EF las descubriría solas por nombre; escribirlas deja el mapa a la vista.
        modelo.Entity<Categoria>().HasMany(c => c.Productos).WithOne(p => p.Categoria).HasForeignKey(p => p.CategoriaId);
        modelo.Entity<Cliente>().HasMany(c => c.Pedidos).WithOne(p => p.Cliente).HasForeignKey(p => p.ClienteId);
        modelo.Entity<Pedido>().HasMany(p => p.Detalles).WithOne(d => d.Pedido).HasForeignKey(d => d.PedidoId);

        // Las funciones que Application DECLARA (FuncionesSql) se TRADUCEN aquí, el único lugar que sabe que es SQL Server.
        // DATEDIFF(DAY, a, b): el primer argumento es una palabra clave, no un valor; va como fragmento de SQL literal.
        foreach (var metodo in typeof(FuncionesSql).GetMethods().Where(m => m.Name == nameof(FuncionesSql.DiasEntre)))
            modelo.HasDbFunction(metodo).HasTranslation(args => new SqlFunctionExpression(
                "DATEDIFF", [new SqlFragmentExpression("DAY"), args[0], args[1]],
                nullable: true, argumentsPropagateNullability: [false, true, true], typeof(int), typeMapping: null));

        // Convención de la base: las columnas de id terminan en «ID» (PaisID); en C#, en «Id» (PaisId).
        // Un solo recorrido por el modelo evita 20 líneas de HasColumnName.
        foreach (var entidad in modelo.Model.GetEntityTypes())
            foreach (var propiedad in entidad.GetProperties().Where(p => p.Name.EndsWith("Id", StringComparison.Ordinal)))
                propiedad.SetColumnName(propiedad.Name[..^2] + "ID");
    }

    // Solo lectura de verdad: si alguien intenta guardar, falla fuerte (es un bug, no una regla de negocio).
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("La célula Consultas es de solo lectura: la base Musa no se modifica desde aquí (D6).");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("La célula Consultas es de solo lectura: la base Musa no se modifica desde aquí (D6).");
}
