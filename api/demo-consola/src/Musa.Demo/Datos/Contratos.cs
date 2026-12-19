using Musa.Demo.Mensajeria;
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
    /// <summary>
    /// Escena 27 · DC23: el pedido y las hormonas que hay que avisar se guardan JUNTOS (en SQL, la misma transacción).
    /// Sin hormonas es el guardar de siempre.
    /// </summary>
    Task GuardarAsync(Pedido pedido, IReadOnlyList<IHormona>? hormonas = null, CancellationToken ct = default);

    /// <summary>La bandeja de salida vive en la misma base que los pedidos: por eso guardar y encolar pueden ser uno.</summary>
    BandejaDeSalida BandejaDeSalida { get; }
    Pedido? Obtener(int pedidoId);
    IReadOnlyList<Pedido> Todos();
}
