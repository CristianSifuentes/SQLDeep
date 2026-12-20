namespace Musa.Consultas.Application.Modelo;

// Las 9 tablas de sqlserver/01_crear_tablas.sql, tal cual (D6: la base manda; sin migraciones).
// Son MODELOS DE LECTURA, no entidades de dominio: no tienen reglas, solo forma. Las reglas viven en las
// células Catálogo y Ventas. init: una vez que EF materializa la fila, nadie la cambia.
// Las propiedades de navegación (Pais, Cliente, Detalles…) permiten escribir joins como «c.Pais.NombrePais».

// ===== Capa 1: catálogos =====
public sealed class Pais
{
    public int PaisId { get; init; }
    public string CodigoPais { get; init; } = "";
    public string NombrePais { get; init; } = "";
    public string Continente { get; init; } = "";
}

public sealed class Categoria
{
    public int CategoriaId { get; init; }
    public string NombreCategoria { get; init; } = "";
    public string? Descripcion { get; init; }
    public List<Producto> Productos { get; init; } = [];
}

public sealed class TipoCliente
{
    public int TipoClienteId { get; init; }
    public string NombreTipo { get; init; } = "";
    public string? Descripcion { get; init; }
}

// ===== Capa 2: operación =====
public sealed class Sucursal
{
    public int SucursalId { get; init; }
    public string NombreSucursal { get; init; } = "";
    public string Ciudad { get; init; } = "";
    public int PaisId { get; init; }
    public Pais Pais { get; init; } = null!;
    public string DireccionCompleta { get; init; } = "";
    public bool Activo { get; init; }
}

public sealed class Empleado
{
    public int EmpleadoId { get; init; }
    public string Nombre { get; init; } = "";
    public string Apellido { get; init; } = "";
    public string Email { get; init; } = "";
    public int SucursalId { get; init; }
    public Sucursal Sucursal { get; init; } = null!;
    public DateOnly FechaIngreso { get; init; }   // DATE → DateOnly (sin hora)
    public string Cargo { get; init; } = "";
    public bool Activo { get; init; }
}

public sealed class Cliente
{
    public int ClienteId { get; init; }
    public string Nombre { get; init; } = "";
    public string Apellido { get; init; } = "";
    public string Email { get; init; } = "";
    public string? Telefono { get; init; }        // la única columna opcional: NULL en la base → null aquí
    public int PaisId { get; init; }
    public Pais Pais { get; init; } = null!;
    public string Ciudad { get; init; } = "";
    public int TipoClienteId { get; init; }
    public TipoCliente TipoCliente { get; init; } = null!;
    public DateOnly FechaRegistro { get; init; }
    public bool Activo { get; init; }
    public List<Pedido> Pedidos { get; init; } = [];
}

public sealed class Producto
{
    public int ProductoId { get; init; }
    public string CodigoProducto { get; init; } = "";
    public string NombreProducto { get; init; } = "";
    public int CategoriaId { get; init; }
    public Categoria Categoria { get; init; } = null!;
    public decimal Precio { get; init; }           // precio de HOY
    public int Stock { get; init; }
    public string? Descripcion { get; init; }
    public bool Activo { get; init; }
}

// ===== Capa 3: ventas =====
public sealed class Pedido
{
    public int PedidoId { get; init; }
    public int ClienteId { get; init; }
    public Cliente Cliente { get; init; } = null!;
    public int SucursalId { get; init; }
    public Sucursal Sucursal { get; init; } = null!;
    public int EmpleadoId { get; init; }
    public Empleado Empleado { get; init; } = null!;
    public DateTime FechaPedido { get; init; }     // DATETIME2(0): fecha CON hora
    public string Estado { get; init; } = "";       // 'Completado', 'En proceso', 'Enviado', 'Cancelado'
    public decimal Total { get; init; }
    public string? Notas { get; init; }
    public List<DetallePedido> Detalles { get; init; } = [];
}

// ===== Capa 4: tabla intermedia N:M =====
public sealed class DetallePedido
{
    public int DetalleId { get; init; }
    public int PedidoId { get; init; }
    public Pedido Pedido { get; init; } = null!;
    public int ProductoId { get; init; }
    public Producto Producto { get; init; } = null!;
    public int Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }   // la FOTO: el precio al momento de la venta
}
