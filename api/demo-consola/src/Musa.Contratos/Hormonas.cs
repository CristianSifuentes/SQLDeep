
namespace Musa.Contratos;

// Escena 36 · las hormonas viven en el contrato: lo que comparten los procesos es esto y nada más.

// Hormonas de integración: lo que una célula publica para quien quiera escuchar.
// SubdivisionEnvioId llegó con la escena 12: es opcional al final, así los receptores viejos no cambian.
// Moneda llegó con la escena 16, con la misma regla. Un evento sin moneda está en la moneda base (lector tolerante).
// EventoId llegó con la escena 20 (DC21) sin tocar ningún constructor: nace solo, viaja con el evento y un duplicado lo repite.
public sealed record PedidoCreado(int PedidoId, int ClienteId, decimal Total, int? SubdivisionEnvioId = null,
                                  string? Moneda = null) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
    /// <summary>Escena 42 · cuándo ocurrió el hecho (R20). Nace sola, como EventoId; null = un mensaje viejo que no lo decía.</summary>
    public DateTimeOffset? OcurrioEn { get; init; } = DateTimeOffset.UtcNow;
    public Dinero TotalConMoneda => new(Total, Moneda ?? Dinero.MonedaBase);
}

// Variantes llegó con la escena 14, con la misma regla: se AGREGA un campo opcional al final; Lineas no se renombra ni se quita.
// Un receptor viejo sigue leyendo Lineas (por producto); uno nuevo lee Variantes. En un bus real (JSON) agregar es
// compatible, renombrar o quitar no lo es.
public sealed record PedidoEnviado(int PedidoId, int ClienteId, IReadOnlyList<(int ProductoId, int Cantidad)> Lineas,
                                   IReadOnlyList<(int VarianteId, int Cantidad)>? Variantes = null) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
    /// <summary>Escena 42 · cuándo ocurrió el hecho (R20). Nace sola, como EventoId; null = un mensaje viejo que no lo decía.</summary>
    public DateTimeOffset? OcurrioEn { get; init; } = DateTimeOffset.UtcNow;
}

// Escena 25 · R17. Una hormona NUEVA en vez de cambiar el significado de la vieja: PedidoEnviado sigue diciendo
// "salió el pedido entero" y llega una sola vez; SubPedidoEnviado dice "salió la parte de este vendedor".
// Quien quiera enterarse por partes se suscribe a la nueva; nadie que ya escuchaba se entera de nada distinto.
public sealed record SubPedidoEnviado(int PedidoId, int ClienteId, int VendedorId,
                                      IReadOnlyList<(int VarianteId, int Cantidad)> Variantes) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
    /// <summary>Escena 42 · cuándo ocurrió el hecho (R20). Nace sola, como EventoId; null = un mensaje viejo que no lo decía.</summary>
    public DateTimeOffset? OcurrioEn { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Escena 20 · DC21 (mínimo): toda hormona tiene identidad. El EventoId nace con el evento y viaja con él:
/// si el mismo hecho llega dos veces, trae el mismo id. Dos hechos distintos con el mismo contenido traen ids distintos.
/// </summary>
public interface IHormona
{
    Guid EventoId { get; }

    /// <summary>Escena 42 · R20: un hecho sin hora no se puede ordenar ni auditar. Null solo en mensajes anteriores a la escena.</summary>
    DateTimeOffset? OcurrioEn { get; }
}
