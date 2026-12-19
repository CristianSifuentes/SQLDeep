namespace Musa.Demo.Dominio;

// Escena 18 · un contador no es una cosa. "Stock 1" dice cuántas quedan; un EJEMPLAR dice cuál: la foto 3/5, firmada,
// con su propio certificado. En el arte, la unidad física importa: no se vende "una de 5", se vende la 3/5.
//
// Caso más simple: las variantes de siempre son FUNGIBLES (cualquier unidad sirve) y se siguen contando con un número.
// Solo una variante marcada PorEjemplar se vende ejemplar por ejemplar.

/// <summary>Una unidad física concreta de una variante que se vende por ejemplar.</summary>
public sealed record Ejemplar(int EjemplarId, int VarianteId, string Numeracion)
{
    /// <summary>Los ejemplares de una edición numerada: 1/N … N/N, con ids consecutivos.</summary>
    public static IReadOnlyList<Ejemplar> Edicion(int primerId, int varianteId, int tirada) =>
        [.. Enumerable.Range(1, tirada).Select(n => new Ejemplar(primerId + n - 1, varianteId, $"{n}/{tirada}"))];

    /// <summary>Una obra única: un solo ejemplar.</summary>
    public static Ejemplar Unico(int ejemplarId, int varianteId) => new(ejemplarId, varianteId, "pieza única");
}
