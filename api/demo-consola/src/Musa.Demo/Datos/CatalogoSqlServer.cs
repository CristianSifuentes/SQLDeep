using Microsoft.Data.SqlClient;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Datos;

/// <summary>
/// La misma membrana (ILectorCatalogo), pero leyendo la base Musa real.
/// Solo SELECT: el demo nunca inserta, actualiza ni borra.
/// Se activa con la variable de entorno MUSA_CONN.
/// </summary>
public sealed class CatalogoSqlServer(string cadenaConexion) : ILectorCatalogo
{
    public string Origen => "SQL Server (base Musa, solo lectura)";

    public Task<IReadOnlyList<Pais>> PaisesAsync(CancellationToken ct = default) => Leer(
        "SELECT PaisID, CodigoPais, NombrePais, Continente FROM Paises",
        r => new Pais(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3)), ct);

    public Task<IReadOnlyList<Sucursal>> SucursalesAsync(CancellationToken ct = default) => Leer(
        "SELECT SucursalID, NombreSucursal, Ciudad, PaisID FROM Sucursales WHERE Activo = 1",
        r => new Sucursal(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3)), ct);

    public Task<IReadOnlyList<Empleado>> EmpleadosAsync(CancellationToken ct = default) => Leer(
        "SELECT EmpleadoID, Nombre, Apellido, SucursalID, Cargo FROM Empleados WHERE Activo = 1",
        r => new Empleado(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetString(4)), ct);

    public Task<IReadOnlyList<TipoCliente>> TiposClienteAsync(CancellationToken ct = default) => Leer(
        "SELECT TipoClienteID, NombreTipo FROM TiposCliente",
        r => new TipoCliente(r.GetInt32(0), r.GetString(1)), ct);

    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default) => Leer(
        "SELECT ClienteID, Nombre, Apellido, PaisID, TipoClienteID, Ciudad FROM Clientes WHERE Activo = 1",
        r => new Cliente(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt32(4),
                         r.IsDBNull(5) ? null : r.GetString(5)), ct);

    // Las categorías 9–11 llamadas 'string' son basura de Swagger: se filtran aquí.
    public Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct = default) => Leer(
        "SELECT CategoriaID, NombreCategoria FROM Categorias WHERE NombreCategoria <> N'string'",
        r => new Categoria(r.GetInt32(0), r.GetString(1)), ct);

    public Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default) => Leer(
        "SELECT ProductoID, CodigoProducto, NombreProducto, CategoriaID, Precio, Stock FROM Productos WHERE Activo = 1",
        r => new Producto(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetDecimal(4), r.GetInt32(5)), ct);

    private async Task<IReadOnlyList<T>> Leer<T>(string sql, Func<SqlDataReader, T> mapear, CancellationToken ct)
    {
        await using var conexion = new SqlConnection(cadenaConexion);
        await conexion.OpenAsync(ct);
        await using var comando = new SqlCommand(sql, conexion);
        await using var lector = await comando.ExecuteReaderAsync(ct);

        var filas = new List<T>();
        while (await lector.ReadAsync(ct))
            filas.Add(mapear(lector));
        return filas;
    }
}
