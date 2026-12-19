using System.Collections.Concurrent;
using Musa.Demo.Puertos;

namespace Musa.Demo.Datos;

/// <summary>Escena 29 · el registro en memoria. TryAdd es el compare-and-set: el primero que llega se queda con el acuerdo.</summary>
public sealed class AcuerdosEnMemoria : IRegistroAcuerdos
{
    private readonly ConcurrentDictionary<int, int> _usados = new();

    public bool IntentarUsar(int negociacionId, int pedidoId) => _usados.TryAdd(negociacionId, pedidoId);

    public void Liberar(int negociacionId, int pedidoId) =>
        _usados.TryRemove(new KeyValuePair<int, int>(negociacionId, pedidoId)); // solo si sigue siendo de ese pedido

    public int? UsadoPor(int negociacionId) => _usados.TryGetValue(negociacionId, out var p) ? p : null;
}
