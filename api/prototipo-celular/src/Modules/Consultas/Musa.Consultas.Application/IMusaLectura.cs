using Musa.Consultas.Application.Modelo;

namespace Musa.Consultas.Application;

/// <summary>
/// El PUERTO de lectura de la célula Consultas: las 9 tablas como IQueryable&lt;T&gt;.
/// IQueryable (no IEnumerable) es la decisión clave: cada consulta se arma como un ÁRBOL DE EXPRESIÓN
/// que el proveedor (EF Core) traduce a SQL. Nada se lee hasta materializar (ToListAsync, FirstAsync, CountAsync…).
/// Lo implementa MusaDbContext en Infrastructure; las pruebas también podrían darle listas en memoria (.AsQueryable()).
/// </summary>
public interface IMusaLectura
{
    IQueryable<Pais> Paises { get; }
    IQueryable<Categoria> Categorias { get; }
    IQueryable<TipoCliente> TiposCliente { get; }
    IQueryable<Sucursal> Sucursales { get; }
    IQueryable<Empleado> Empleados { get; }
    IQueryable<Cliente> Clientes { get; }
    IQueryable<Producto> Productos { get; }
    IQueryable<Pedido> Pedidos { get; }
    IQueryable<DetallePedido> DetallePedidos { get; }

    /// <summary>
    /// SQL escrito a mano, PARAMETRIZADO. FormattableString no es un string: guarda el formato y los valores por separado,
    /// y EF convierte cada {valor} en un parámetro @p0. Concatenar un string común aquí sería SQL injection; con
    /// FormattableString el compilador no te deja olvidarlo. El resultado sigue siendo IQueryable: se puede componer encima.
    /// </summary>
    IQueryable<T> Sql<T>(FormattableString sql);
}
