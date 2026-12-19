using System.Collections.Concurrent;

namespace Musa.Demo.Mensajeria;

/// <summary>
/// Escena 20 · DC21 (mínimo): toda hormona tiene identidad. El EventoId nace con el evento y viaja con él:
/// si el mismo hecho llega dos veces, trae el mismo id. Dos hechos distintos con el mismo contenido traen ids distintos.
/// </summary>
public interface IHormona
{
    Guid EventoId { get; }
}

/// <summary>
/// Escena 20 · DC22: la bandeja de entrada. Recuerda, POR RECEPTOR, qué eventos ya procesó, para que un duplicado
/// no produzca dos efectos (R18). Vive del lado de quien recibe: con un broker, cada consumidor tendría la suya,
/// guardada en la MISMA transacción que su efecto (en SQL: tabla (Receptor, EventoId) con PK, insertada junto con el cambio).
/// </summary>
public sealed class BandejaDeEntrada
{
    private readonly ConcurrentDictionary<(string Receptor, Guid EventoId), byte> _procesados = new();

    /// <summary>Atómico: entre dos entregas simultáneas del mismo evento, solo una obtiene true.</summary>
    public bool PrimeraVez(string receptor, Guid eventoId) => _procesados.TryAdd((receptor, eventoId), 0);

    /// <summary>Si el receptor falló, se olvida el evento para que una nueva entrega lo pueda reintentar.</summary>
    public void Olvidar(string receptor, Guid eventoId) => _procesados.TryRemove((receptor, eventoId), out _);

    public int Procesados(string receptor) => _procesados.Keys.Count(k => k.Receptor == receptor);
}
