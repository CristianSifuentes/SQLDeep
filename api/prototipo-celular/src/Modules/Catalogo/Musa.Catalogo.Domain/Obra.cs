using Musa.SharedKernel;

namespace Musa.Catalogo.Domain;

/// ADN de la célula: setters privados y una fábrica que valida (dominio rico).
public sealed class Obra : Entidad
{
    private Obra(int productoId, string nombre, Precio precio)
    {
        ProductoId = productoId;
        Nombre = nombre;
        Precio = precio;
        Activa = true;
    }

    public int ProductoId { get; }
    public string Nombre { get; private set; }
    public Precio Precio { get; private set; }
    public bool Activa { get; private set; }

    public static Result<Obra> Crear(int productoId, string nombre, decimal precio)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return CatalogoErrores.NombreVacio;
        var p = Precio.Crear(precio);
        return p.EsExito ? new Obra(productoId, nombre.Trim(), p.Valor) : p.Error!;
    }

    public void Retirar() => Activa = false;
}

public static class CatalogoErrores
{
    public static readonly Error NombreVacio = Error.Validacion("Obra.NombreVacio", "La obra necesita un nombre.");
    public static readonly Error PrecioNegativo = Error.Validacion("Obra.PrecioNegativo", "El precio no puede ser negativo.");
    public static Error NoEncontrada(int id) => Error.NoEncontrado("Obra.NoEncontrada", $"No existe la obra {id}.");
    public static Error NoDisponible(int id) => Error.Conflicto("Obra.NoDisponible", $"La obra {id} ya no está a la venta.");
}
