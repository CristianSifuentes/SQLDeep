using System.Diagnostics;

namespace Musa.Demo.Mensajeria;

/// <summary>
/// Escena 27 · DC23 para las hormonas. «Guardar y luego publicar» son dos escrituras: si el broker no está, o el proceso se
/// cae entre las dos, el pedido existe y nadie se entera. La bandeja de salida las vuelve UNA: la hormona se guarda con el
/// pedido (misma transacción, ver PedidosEnMemoria) y un relevo la publica después, en orden, hasta que salga.
///
/// Lo que garantiza es «al menos una vez»: si se publica y la confirmación se pierde, se vuelve a publicar con el MISMO
/// EventoId, y la bandeja de entrada de cada receptor (escena 20) lo ignora. Por eso la una sin la otra no sirve.
/// R19 (lado de salida): tras MaxIntentos, la hormona pasa a mensajes muertos para que la vea una persona.
/// </summary>
public sealed class BandejaDeSalida
{
    public const int MaxIntentos = 3;

    private readonly Lock _candado = new();
    private readonly SemaphoreSlim _turno = new(1, 1); // un solo relevo a la vez: el orden de salida es el de llegada
    // Escena 42: cada hormona guarda el contexto de traza de quien la guardó. El relevo puede publicarla minutos después,
    // desde otro hilo o tras un reinicio, y la traza sigue siendo la del pedido (en SQL: una columna Traza en la tabla).
    private readonly List<(IHormona Hormona, int Intentos, ActivityContext Contexto)> _pendientes = [];
    private readonly List<(IHormona Hormona, string Motivo)> _muertas = [];

    public IReadOnlyList<IHormona> Pendientes { get { lock (_candado) return [.. _pendientes.Select(p => p.Hormona)]; } }
    public IReadOnlyList<(IHormona Hormona, string Motivo)> MensajesMuertos { get { lock (_candado) return [.. _muertas]; } }

    /// <summary>Solo lo llama quien guarda, dentro de su transacción. Aquí no se publica nada.</summary>
    public void Encolar(IEnumerable<IHormona> hormonas)
    {
        var contexto = Activity.Current?.Context ?? default;
        lock (_candado) _pendientes.AddRange(hormonas.Select(h => (h, 0, contexto)));
    }

    /// <summary>
    /// Una vuelta del relevo: publica en orden de llegada y se detiene en la primera que no sale (PedidoCreado antes que
    /// PedidoEnviado). Seguro de llamar muchas veces y desde muchos hilos. Devuelve cuántas salieron.
    /// </summary>
    public async Task<int> DespacharAsync(IBusDeEventos bus, CancellationToken ct = default)
    {
        await _turno.WaitAsync(ct);
        try
        {
            var publicadas = 0;
            while (true)
            {
                IHormona hormona;
                ActivityContext contexto;
                lock (_candado)
                {
                    if (_pendientes.Count == 0) return publicadas;
                    (hormona, _, contexto) = _pendientes[0];
                }
                using var despacho = Trazas.Fuente.StartActivity($"despachar {hormona.GetType().Name}", ActivityKind.Internal, contexto);
                try
                {
                    await bus.PublicarAsync<object>(hormona, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    despacho?.SetStatus(ActivityStatusCode.Error, ex.Message); // la traza muestra el intento que no salió
                    lock (_candado)
                    {
                        var intentos = _pendientes[0].Intentos + 1;
                        if (intentos < MaxIntentos)
                        {
                            _pendientes[0] = (hormona, intentos, contexto);
                            return publicadas; // queda primera en la fila: la próxima vuelta la reintenta
                        }
                        _pendientes.RemoveAt(0);
                        _muertas.Add((hormona, $"{intentos} intentos: {ex.Message}"));
                    }
                    continue; // la muerta deja pasar a las que siguen
                }
                lock (_candado) _pendientes.RemoveAt(0);
                publicadas++;
            }
        }
        finally
        {
            _turno.Release();
        }
    }
}
