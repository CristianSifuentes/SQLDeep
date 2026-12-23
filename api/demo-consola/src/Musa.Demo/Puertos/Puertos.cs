using Musa.Demo.Mensajeria;
using Musa.Demo.Dominio;

namespace Musa.Demo.Puertos;

// Escena 38 · cierra R2. Los PUERTOS: lo que el núcleo (Aplicación, Mensajería, Curación, Liquidaciones) le pide al mundo.
// Viven aquí, del lado de quien los usa, y Datos/ solo los implementa (memoria o SQL Server). Antes vivían en Datos/,
// junto a sus implementaciones: para pedir «dame los clientes» había que mirar la carpeta de quien los guarda.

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

/// <summary>
/// Escena 29 · quién usó cada precio acordado. Como la reserva de un ejemplar (escena 18): la garantía «una sola vez, entre
/// TODOS los pedidos» no la puede dar un pedido, la da una operación atómica. En SQL: UPDATE AcuerdosDePrecio SET PedidoID = @p
/// WHERE NegociacionID = @n AND PedidoID IS NULL, y gana quien obtiene @@ROWCOUNT = 1 (liberable al cancelar, G12).
/// </summary>
public interface IRegistroAcuerdos
{
    /// <summary>Atómico: entre muchos pedidos a la vez, uno solo obtiene true. Un acuerdo ya usado, aunque sea por el mismo pedido, da false.</summary>
    bool IntentarUsar(int negociacionId, int pedidoId);
    void Liberar(int negociacionId, int pedidoId);
    int? UsadoPor(int negociacionId);
}

/// <summary>
/// Segregación de interfaces: la geografía es un contrato aparte; no engordamos ILectorCatalogo
/// ni obligamos a quien solo lee productos a conocer subdivisiones.
/// </summary>
public interface ILectorGeografia
{
    Task<IReadOnlyList<Subdivision>> SubdivisionesAsync(CancellationToken ct = default);

    /// <summary>Traduce la Ciudad (texto libre) a una subdivisión. Null si el país no se reporta por subdivisión.</summary>
    Task<Subdivision?> ResolverAsync(int paisId, string? ciudad, CancellationToken ct = default);
}

/// <summary>
/// Contrato aparte (segregación de interfaces): quien lee productos no tiene por qué saber del organigrama.
/// </summary>
public interface ILectorOrganigrama
{
    /// <summary>Lo que sería la columna Empleados.JefeID.</summary>
    Task<IReadOnlyList<RelacionJefe>> RelacionesAsync(CancellationToken ct = default);

    /// <summary>Puestos que el organigrama necesita y que hoy no existen en Musa.</summary>
    Task<IReadOnlyList<Empleado>> PuestosNuevosAsync(CancellationToken ct = default);
}

/// <summary>
/// Lectura de variantes (futura tabla Variantes). Interfaz NUEVA y aparte: ILectorCatalogo no se tocó,
/// y quien solo lista el catálogo (reportes, Rx, cotizador) no carga con variantes (segregación de interfaces).
/// </summary>
public interface ILectorVariantes
{
    Task<IReadOnlyList<Variante>> VariantesAsync(CancellationToken ct = default);
}

/// <summary>
/// Quién tiene apartado cada ejemplar. La operación clave es ATÓMICA: entre muchos que lo intentan a la vez, gana uno.
/// En SQL Server sería un UPDATE condicional ("… SET PedidoID = @p WHERE EjemplarID = @e AND libre") que solo vale si
/// @@ROWCOUNT = 1, o un índice UNIQUE sobre las reservas activas: la base decide, no un "if" leído antes.
/// </summary>
public interface IRegistroReservas
{
    bool IntentarReservar(int ejemplarId, int pedidoId, DateTimeOffset vence, DateTimeOffset ahora);
    bool Confirmar(int ejemplarId, int pedidoId);
    void Liberar(int ejemplarId, int pedidoId);
    int? ApartadoPor(int ejemplarId, DateTimeOffset ahora);
}

/// <summary>Lectura de creadores y autorías (futuras tablas Creadores y Autorias). Interfaz nueva; nada existente la necesita.</summary>
public interface ILectorCreadores
{
    Task<IReadOnlyList<Creador>> CreadoresAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Autoria>> AutoriasAsync(CancellationToken ct = default);
}

/// <summary>Lectura de vendedores (futura tabla Vendedores). Interfaz nueva y aparte: nada existente la necesita.</summary>
public interface ILectorVendedores
{
    Task<IReadOnlyList<Vendedor>> VendedoresAsync(CancellationToken ct = default);
}
