using Musa.Demo.Puertos;
using System.Collections.Concurrent;

namespace Musa.Demo.Datos;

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
