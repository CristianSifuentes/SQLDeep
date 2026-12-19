using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Datos;

/// <summary>
/// Catálogo con filas REALES copiadas de la base Musa (IDs, nombres y precios).
/// Simula la latencia de una base remota para que lo asíncrono se note.
/// </summary>
public sealed class CatalogoEnMemoria(TimeSpan latencia) : ILectorCatalogo
{
    public CatalogoEnMemoria() : this(TimeSpan.FromMilliseconds(150)) { }

    public string Origen => $"memoria (filas reales de Musa, latencia simulada {latencia.TotalMilliseconds:0} ms)";

    private static readonly Pais[] Paises =
    [
        new(1, "AR", "Argentina", "América del Sur"),
        new(2, "CL", "Chile", "América del Sur"),
        new(10, "EC", "Ecuador", "América del Sur"),
    ];

    private static readonly Sucursal[] Sucursales =
    [
        new(1, "Sucursal Buenos Aires Centro", "Buenos Aires", 1),
        new(2, "Sucursal Palermo", "Buenos Aires", 1),
        new(3, "Sucursal Córdoba", "Córdoba", 1),
        new(4, "Sucursal Santiago Centro", "Santiago", 2),
        new(5, "Sucursal Providencia", "Santiago", 2),
        new(17, "Sucursal Quito", "Quito", 10),
        new(18, "Sucursal Guayaquil", "Guayaquil", 10),
    ];

    private static readonly Empleado[] Empleados =
    [
        new(1, "Carlos", "García", 1, "Gerente de Sucursal"),
        new(2, "María", "López", 2, "Jefe de Ventas"),
        new(3, "Juan", "Martínez", 3, "Vendedor Senior"),
        new(4, "Ana", "Rodríguez", 4, "Vendedor Junior"),
        new(5, "Luis", "González", 5, "Cajero"),
        new(17, "Alejandro", "Díaz", 17, "Cajero"),
        new(18, "Lucía", "Cruz", 18, "Asesor de Cliente"),
        new(21, "Carlos", "García", 1, "Vendedor Senior"),
        new(22, "María", "López", 2, "Vendedor Junior"),
        new(23, "Juan", "Martínez", 3, "Cajero"),
        new(24, "Ana", "Rodríguez", 4, "Asesor de Cliente"),
        new(25, "Luis", "González", 5, "Gerente de Sucursal"),
        new(37, "Alejandro", "Díaz", 17, "Gerente de Sucursal"),
        new(38, "Lucía", "Cruz", 18, "Jefe de Ventas"),
    ];

    private static readonly TipoCliente[] Tipos =
    [
        new(1, "Regular"), new(2, "Premium"), new(3, "Corporativo"), new(4, "VIP"),
    ];

    private static readonly Cliente[] Clientes =
    [
        new(2, "Florencia", "López", 2, 3, "Valparaíso"),
        new(6, "Agustina", "Hernández", 2, 2, "Antofagasta"),
        new(8, "Luciana", "Sánchez", 2, 1, "Concepción"),
        new(16, "Jimena", "Ramos", 1, 1, "Mendoza"),
        new(21, "Antonio", "García", 2, 1, "Santiago"),
        new(33, "Santiago", "Morales", 10, 1, "Quito"),
        new(42, "Renata", "López", 10, 1, "Guayaquil"),
        new(71, "Emilio", "Flores", 10, 2, "Manta"),
        new(94, "Valentina", "Castro", 1, 4, "Córdoba"),
    ];

    private static readonly Categoria[] Categorias =
    [
        new(1, "Pintura"), new(2, "Escultura"), new(3, "Fotografía"), new(4, "Materiales de Arte"),
        new(5, "Cerámica"), new(6, "Libros de Arte"), new(7, "Grabado y Serigrafía"), new(8, "Ilustración y Láminas"),
    ];

    private static readonly Producto[] Productos =
    [
        new(1, "PINT-001", "Óleo Atardecer en los Andes", 1, 2299.99m, 399),
        new(2, "PINT-002", "Acuarela Puerto de Valparaíso", 1, 389.99m, 18),
        new(3, "PINT-003", "Acrílico Ritmo Urbano", 1, 599.99m, 142),
        new(11, "ESC-003", "Resina Bailarina", 2, 89.99m, 427),
        new(12, "ESC-004", "Piedra Pachamama", 2, 249.99m, 44),
        new(15, "FOTO-001", "Fotografía Salar de Uyuni", 3, 599.99m, 428),
        new(21, "MAT-002", "Óleos Profesionales 6 Colores", 4, 14.99m, 63),
        new(22, "MAT-003", "Bloc de Acuarela 300 g A4", 4, 22.99m, 180),
        new(24, "CER-001", "Vasija Ceremonial de Gres", 5, 899.99m, 23),
        new(31, "LIB-003", "Modos de Ver - John Berger", 6, 24.99m, 439),
        new(33, "GRAB-001", "Xilografía Selva", 7, 139.99m, 337),
        new(36, "ILUS-001", "Ilustración Ciudad Neón", 8, 89.99m, 329),
    ];

    public Task<IReadOnlyList<Pais>> PaisesAsync(CancellationToken ct = default) => Leer(Paises, ct);
    public Task<IReadOnlyList<Sucursal>> SucursalesAsync(CancellationToken ct = default) => Leer(Sucursales, ct);
    public Task<IReadOnlyList<Empleado>> EmpleadosAsync(CancellationToken ct = default) => Leer(Empleados, ct);
    public Task<IReadOnlyList<TipoCliente>> TiposClienteAsync(CancellationToken ct = default) => Leer(Tipos, ct);
    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default) => Leer(Clientes, ct);
    public Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct = default) => Leer(Categorias, ct);
    public Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default) => Leer(Productos, ct);

    // Espera de E/S simulada: no ocupa ningún hilo mientras "viaja" la consulta.
    private async Task<IReadOnlyList<T>> Leer<T>(T[] filas, CancellationToken ct)
    {
        await Task.Delay(latencia, ct);
        return filas;
    }
}
