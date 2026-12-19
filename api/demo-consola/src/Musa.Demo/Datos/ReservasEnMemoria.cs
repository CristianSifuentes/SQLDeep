using System.Collections.Concurrent;

namespace Musa.Demo.Datos;

/// <summary>
/// Quién tiene apartado cada ejemplar. La operación clave es ATÓMICA: entre muchos que lo intentan a la vez, gana uno.
/// En SQL Server sería un UPDATE condicional ("… SET PedidoID = @p WHERE EjemplarID = @e AND libre") que solo vale si
/// @@ROWCOUNT = 1, o un índice UNIQUE sobre las reservas activas: la base decide, no un "if" leído antes.
/// </summary>
public interface IRegistroReservas
{
    bool IntentarReservar(int ejemplarId, int pedidoId, DateTimeOffset vence, DateTimeOffset ahora);
    bool Confirmar(int ejemplarId, int pedidoId);
    void Liberar(int ejemplarId, int pedidoId);
    int? ApartadoPor(int ejemplarId, DateTimeOffset ahora);
}

public sealed class ReservasEnMemoria : IRegistroReservas
{
    private readonly ConcurrentDictionary<int, (int PedidoId, DateTimeOffset Vence)> _reservas = new();

    public bool IntentarReservar(int ejemplarId, int pedidoId, DateTimeOffset vence, DateTimeOffset ahora)
    {
        while (true)
        {
            if (_reservas.TryAdd(ejemplarId, (pedidoId, vence))) return true;                 // estaba libre: gané
            if (!_reservas.TryGetValue(ejemplarId, out var actual)) continue;                 // se liberó entre medio: reintento
            if (actual.PedidoId == pedidoId) return true;                                     // ya era mío
            if (actual.Vence > ahora) return false;                                           // es de otro y sigue vigente
            if (_reservas.TryUpdate(ejemplarId, (pedidoId, vence), actual)) return true;      // venció: compito por ella (CAS)
        }
    }

    public bool Confirmar(int ejemplarId, int pedidoId) =>
        _reservas.TryGetValue(ejemplarId, out var actual) && actual.PedidoId == pedidoId
        && _reservas.TryUpdate(ejemplarId, (pedidoId, DateTimeOffset.MaxValue), actual);      // vendido: ya no vence

    public void Liberar(int ejemplarId, int pedidoId)
    {
        if (_reservas.TryGetValue(ejemplarId, out var actual) && actual.PedidoId == pedidoId)
            _reservas.TryRemove(new KeyValuePair<int, (int, DateTimeOffset)>(ejemplarId, actual));
    }

    public int? ApartadoPor(int ejemplarId, DateTimeOffset ahora) =>
        _reservas.TryGetValue(ejemplarId, out var r) && r.Vence > ahora ? r.PedidoId : null;
}
