namespace Musa.Demo.Dominio;

// Las 9 tablas de Musa. Siete son catálogos/maestros inmutables (records);
// Pedidos + DetallePedidos forman la célula viva (ver Pedido.cs).

public sealed record Pais(int PaisId, string CodigoPais, string NombrePais, string Continente);

public sealed record Sucursal(int SucursalId, string NombreSucursal, string Ciudad, int PaisId);

public sealed record Empleado(int EmpleadoId, string Nombre, string Apellido, int SucursalId, string Cargo);

public sealed record TipoCliente(int TipoClienteId, string NombreTipo);

public sealed record Cliente(int ClienteId, string Nombre, string Apellido, int PaisId, int TipoClienteId,
                            string? Ciudad = null)
{
    public string NombreCompleto => $"{Nombre} {Apellido}";
}

public sealed record Categoria(int CategoriaId, string NombreCategoria);

public sealed record Producto(int ProductoId, string CodigoProducto, string NombreProducto,
                             int CategoriaId, decimal Precio, int Stock);
