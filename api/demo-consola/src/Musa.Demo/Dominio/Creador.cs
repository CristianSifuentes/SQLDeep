namespace Musa.Demo.Dominio;

// Escena 19 · quién creó cada cosa. Hoy Musa no lo sabe: los autores van escritos dentro del nombre del producto
// ("Modos de Ver - John Berger") y las obras de arte no tienen autor registrado.
//
// Decisión provisional G2: Gombrich (autor), Marni (marca), una editorial y un ilustrador son el MISMO concepto, Creador.
// Lo que cambia es el ROL, y el rol vive en la relación con cada producto, no en la persona: Frida Kahlo es autora
// Y artista de su diario. Un Creador no es una Cuenta (Gombrich nunca tendrá una) ni un Vendedor (una galería vende,
// el artista crea).

public enum RolCreador { Artista, Autor, Editorial, Marca }

/// <summary>Quien crea. Sin tipo fijo: el rol depende de qué creó.</summary>
public sealed record Creador(int CreadorId, string Nombre);

/// <summary>Una fila de la futura tabla Autorias: este creador, en este rol, en este producto. Un producto puede tener varias.</summary>
public sealed record Autoria(int ProductoId, int CreadorId, RolCreador Rol);

/// <summary>Las autorías de un producto. Vacío significa "sin registrar": nunca se inventa un creador.</summary>
public static class Autorias
{
    public static IReadOnlyList<(Creador Creador, RolCreador Rol)> De(int productoId, IEnumerable<Autoria> autorias,
                                                                      IReadOnlyDictionary<int, Creador> creadores) =>
        [.. autorias.Where(a => a.ProductoId == productoId).OrderBy(a => a.Rol).Select(a => (creadores[a.CreadorId], a.Rol))];
}
