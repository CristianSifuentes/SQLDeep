namespace Musa.Demo.Dominio;

// Escena 39 · cierra R6. Las reglas de envío preguntaban «¿la categoría es 1, 2 o 5?». Ahora preguntan «¿es frágil?».
// Qué categoría es frágil u original es un DATO de referencia (en SQL: CategoriaCapacidades (CategoriaID, Capacidad)),
// no una regla: una categoría nueva («Vitrales») se marca frágil agregando una fila, sin tocar ninguna regla.

public static class Capacidad
{
    public const string Fragil = "frágil";
    public const string Original = "original";
}

public sealed class CapacidadesPorCategoria(IReadOnlyDictionary<int, IReadOnlySet<string>> porCategoria)
{
    private static readonly IReadOnlySet<string> Ninguna = new HashSet<string>();

    /// <summary>
    /// Caso más simple: los datos de referencia de HOY, en un solo lugar y con nombre (antes, repartidos como ids dentro de
    /// cada regla). 1 Pintura · 2 Escultura · 3 Fotografía · 5 Cerámica. Cargarlos de la base es un adaptador, no otra regla.
    /// </summary>
    public static readonly CapacidadesPorCategoria DeHoy = new(new Dictionary<int, IReadOnlySet<string>>
    {
        [1] = new HashSet<string> { Capacidad.Fragil, Capacidad.Original },
        [2] = new HashSet<string> { Capacidad.Fragil, Capacidad.Original },
        [3] = new HashSet<string> { Capacidad.Original },
        [5] = new HashSet<string> { Capacidad.Fragil },
    });

    public IReadOnlySet<string> De(int categoriaId) => porCategoria.GetValueOrDefault(categoriaId) ?? Ninguna;
}
