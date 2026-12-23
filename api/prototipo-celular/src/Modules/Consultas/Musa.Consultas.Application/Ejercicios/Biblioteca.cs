using System.Collections.Frozen;

namespace Musa.Consultas.Application.Ejercicios;

/// <summary>
/// La biblioteca del Dynabook: los ejercicios de sqlserver/ que se resuelven LEYENDO, de todos los niveles.
/// (Los que ESCRIBEN en la base, como el 70 o el 95, no viven aquí: son casos de uso de las células Catálogo y Ventas.
/// Ver Experimentos.cs.)
/// </summary>
public static class Biblioteca
{
    public static IReadOnlyList<Ejercicio> Todos { get; } =
    [
        .. NivelBasico.Todos,
        .. NivelMedio.Todos,
        .. NivelAvanzado.Todos,
        .. NivelExperto.Todos,
        .. NivelMuyAvanzado.Todos,
    ];

    /// <summary>
    /// FrozenDictionary (.NET 8+): se construye UNA vez y luego solo se lee. Al congelarse analiza las claves y elige
    /// la estructura de búsqueda más rápida para ESE conjunto. Ideal para catálogos que nunca cambian.
    /// </summary>
    private static readonly FrozenDictionary<int, Ejercicio> PorNumero = Todos.ToFrozenDictionary(e => e.Numero);

    public static Ejercicio? Buscar(int numero) => PorNumero.GetValueOrDefault(numero);
}
