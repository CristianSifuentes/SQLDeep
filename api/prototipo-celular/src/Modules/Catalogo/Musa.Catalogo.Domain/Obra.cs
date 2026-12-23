using Musa.SharedKernel;

namespace Musa.Catalogo.Domain;

/// <summary>
/// ADN de la célula Catálogo: una obra a la venta (la fila de Productos). Setters privados y métodos con nombre de negocio:
/// nadie hace «obra.Stock = 3»; se llama a Reponer(3) o a Reservar(3), y el ADN decide si se puede.
/// </summary>
public sealed class Obra : Entidad
{
    private Obra(string codigo, string nombre, int categoriaId, Precio precio, int stock, string? descripcion)
    {
        Codigo = codigo;
        Nombre = nombre;
        CategoriaId = categoriaId;
        Precio = precio;
        Stock = stock;
        Descripcion = descripcion;
        Activa = true;
    }

    // Para EF: materializa la fila sin pasar por las validaciones (los datos ya están en la base).
    private Obra()
    {
        Codigo = Nombre = "";
        Precio = null!;
    }

    public int ProductoId { get; private set; }
    public string Codigo { get; private set; }
    public string Nombre { get; private set; }
    public int CategoriaId { get; private set; }
    public Precio Precio { get; private set; }
    public int Stock { get; private set; }
    public string? Descripcion { get; private set; }
    public bool Activa { get; private set; }

    public static Result<Obra> Crear(string codigo, string nombre, int categoriaId, decimal precio, int stock, string? descripcion = null)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return CatalogoErrores.CodigoVacio;
        if (string.IsNullOrWhiteSpace(nombre)) return CatalogoErrores.NombreVacio;
        if (stock < 0) return CatalogoErrores.StockNegativo;
        var p = Precio.Crear(precio);
        return p.EsExito
            ? new Obra(codigo.Trim().ToUpperInvariant(), nombre.Trim(), categoriaId, p.Valor, stock, descripcion?.Trim())
            : p.Error!;
    }

    /// <summary>Solo para el adaptador en memoria (en la base, el ID lo pone IDENTITY).</summary>
    public Obra ConId(int id)
    {
        ProductoId = id;
        return this;
    }

    /// <summary>Cambiar el precio deja una SEÑAL INTRACELULAR: Application la traduce en hormona (auditoría, ej. 74).</summary>
    public Result CambiarPrecio(decimal nuevo)
    {
        var p = Precio.Crear(nuevo);
        if (!p.EsExito) return p.Error!;
        if (p.Valor == Precio) return Result.Exito();          // records: igualdad por VALOR, no por referencia
        var anterior = Precio;
        Precio = p.Valor;
        Registrar(new PrecioCambiado(this, anterior.Valor, Precio.Valor));
        return Result.Exito();
    }

    /// <summary>La regla de la reserva, sin tocar nada. La reserva REAL es atómica en la base (ver el repositorio).</summary>
    public Result PuedeReservar(int cantidad) => this switch
    {
        _ when cantidad <= 0 => CatalogoErrores.CantidadInvalida,
        { Activa: false } => CatalogoErrores.NoDisponible(ProductoId),
        { Stock: var s } when s < cantidad => CatalogoErrores.StockInsuficiente(ProductoId, cantidad, s),
        _ => Result.Exito(),
    };

    /// <summary>Descuenta en memoria (adaptador en memoria y pruebas). Si llega a 0, avisa: hay que reponer.</summary>
    public Result Reservar(int cantidad)
    {
        var puede = PuedeReservar(cantidad);
        if (!puede.EsExito) return puede;
        Stock -= cantidad;
        if (Stock == 0) Registrar(new StockAgotadoEnObra(this));
        return Result.Exito();
    }

    public Result Reponer(int cantidad)
    {
        if (cantidad <= 0) return CatalogoErrores.CantidadInvalida;
        Stock += cantidad;
        return Result.Exito();
    }

    public void Retirar() => Activa = false;

    public void Reactivar() => Activa = true;
}

/// <summary>Una categoría del catálogo: un dato de referencia sin reglas propias (la administra el ribosoma).</summary>
public sealed class Categoria
{
    public int CategoriaId { get; set; }
    public string NombreCategoria { get; set; } = "";
    public string? Descripcion { get; set; }
}

public sealed record PrecioCambiado(Obra Obra, decimal Anterior, decimal Nuevo) : IEventoDominio;
public sealed record StockAgotadoEnObra(Obra Obra) : IEventoDominio;

public static class CatalogoErrores
{
    public static readonly Error NombreVacio = Error.Validacion("Obra.NombreVacio", "La obra necesita un nombre.");
    public static readonly Error CodigoVacio = Error.Validacion("Obra.CodigoVacio", "La obra necesita un código (PINT-001…).");
    public static readonly Error PrecioNegativo = Error.Validacion("Obra.PrecioNegativo", "El precio no puede ser negativo.");
    public static readonly Error StockNegativo = Error.Validacion("Obra.StockNegativo", "El stock no puede ser negativo.");
    public static readonly Error CantidadInvalida = Error.Validacion("Obra.CantidadInvalida", "La cantidad debe ser mayor que 0.");
    public static Error NoEncontrada(int id) => Error.NoEncontrado("Obra.NoEncontrada", $"No existe la obra {id}.");
    public static Error NoDisponible(int id) => Error.Conflicto("Obra.NoDisponible", $"La obra {id} ya no está a la venta.");
    public static Error StockInsuficiente(int id, int pedido, int disponible) =>
        Error.Conflicto("Obra.StockInsuficiente", $"La obra {id} no tiene stock suficiente: se pidieron {pedido} y hay {disponible}.");
}
