using Musa.Messaging;

namespace Musa.Ribosoma;

/// <summary>Qué operaciones sintetiza el ribosoma para un recurso. [Flags]: se combinan con | (Lectura | Alta).</summary>
[Flags]
public enum Capacidades
{
    Lectura = 1,
    Alta = 2,
    Cambio = 4,
    Baja = 8,
    Todas = Lectura | Alta | Cambio | Baja,
}

/// <summary>
/// Las reglas propias de una entidad, más allá de lo que el modelo de EF ya sabe (obligatorio, largo máximo).
/// Una interfaz con un solo método: el ribosoma la detecta con un patrón de tipo (if (e is IValidable v)).
/// </summary>
public interface IValidable
{
    IEnumerable<(string Campo, string Mensaje)> Validar();
}

/// <summary>Hormona genérica: «una célula cambió una de sus filas». La ve el microscopio del escritorio.</summary>
public sealed record CelulaModificada(string Celula, string Recurso, string Operacion, int FilaId) : IEventoIntegracion
{
    public Guid Id { get; } = Guid.CreateVersion7();
    public DateTime OcurridoEnUtc { get; } = DateTime.UtcNow;
}

/// <summary>Un campo del esquema que el escritorio usa para dibujar tablas y formularios sin conocer la entidad.</summary>
public sealed record Campo(string Nombre, string Tipo, bool Requerido, int? Largo, bool EsClave, bool Ordenable, string? Referencia);

public sealed record Esquema(string Celula, string Recurso, string Ruta, string Clave, Capacidades Capacidades, IReadOnlyList<Campo> Campos);

/// <summary>Una página por CURSOR (keyset): «Siguiente» es opaco para el cliente; solo hay que devolverlo tal cual.</summary>
public sealed record PaginaRibosoma(IReadOnlyList<OrderedDictionary<string, object?>> Filas, int Total, string? Siguiente);
