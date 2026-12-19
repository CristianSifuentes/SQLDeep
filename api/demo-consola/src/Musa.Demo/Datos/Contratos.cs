using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

// Segregación de interfaces: quien solo LEE el catálogo (reportes, cotizador) no ve
// métodos para guardar pedidos, y quien guarda pedidos no carga con el catálogo.
// ✗ Interfaz gorda: IMusaTodo { ProductosAsync(); GuardarPedido(); BorrarCliente(); ... }

/// <summary>Lectura de los 7 catálogos/maestros. Implementaciones: memoria o SQL Server.</summary>
public interface ILectorCatalogo
{
    string Origen { get; }
    Task<IReadOnlyList<Pais>> PaisesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Sucursal>> SucursalesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Empleado>> EmpleadosAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TipoCliente>> TiposClienteAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default);
}

/// <summary>Pedidos + DetallePedidos. Siempre en memoria: el demo nunca escribe en la base Musa.</summary>
public interface IRepositorioPedidos
{
    int SiguienteId();
    Task GuardarAsync(Pedido pedido, CancellationToken ct = default);
    Pedido? Obtener(int pedidoId);
    IReadOnlyList<Pedido> Todos();
}
