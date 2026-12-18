namespace Musa.Messaging;

/// Hormona (señal EXTRACELULAR): sale por la membrana sin saber quién la recibirá.
public interface IEventoIntegracion
{
    Guid Id { get; }
    DateTime OcurridoEnUtc { get; }
}

/// Receptor: una célula solo reacciona a las hormonas para las que tiene receptor.
public interface IReceptor<in TEvento> where TEvento : IEventoIntegracion
{
    Task ManejarAsync(TEvento evento, CancellationToken ct);
}

/// Torrente sanguíneo: transporta hormonas entre células.
public interface IBusEventos
{
    ValueTask PublicarAsync(IEventoIntegracion evento, CancellationToken ct = default);
}
