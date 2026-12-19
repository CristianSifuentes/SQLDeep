using Musa.Demo.Dominio;

namespace Musa.Demo.Liquidaciones;

/// <summary>
/// DC23 · la bandeja de SALIDA: aprobar y encolar la orden de pago ocurren en el mismo paso atómico (en SQL, la misma
/// transacción). Pagar ocurre DESPUÉS, en ProcesarBandejaAsync. Si el proceso se cae entre los dos, la orden sigue en la
/// bandeja y se paga en la siguiente vuelta: nunca "se aprobó pero nadie se enteró", ni "se pagó sin aprobación".
/// R19 · tras MaxIntentos fallidos, la orden va a mensajes muertos: no se pierde ni se reintenta para siempre; la ve una persona.
/// </summary>
public sealed class ServicioLiquidaciones(IPasarelaPagos pasarela, LibroMayor libro)
{
    public const int MaxIntentos = 3;

    private readonly Lock _transaccion = new();
    private readonly Dictionary<int, Liquidacion> _liquidaciones = [];
    private readonly List<(OrdenDePago Orden, int Intentos)> _pendientes = [];
    private readonly List<(OrdenDePago Orden, string Motivo)> _muertos = [];

    public IReadOnlyList<OrdenDePago> Pendientes { get { lock (_transaccion) return [.. _pendientes.Select(p => p.Orden)]; } }
    public IReadOnlyList<(OrdenDePago Orden, string Motivo)> MensajesMuertos { get { lock (_transaccion) return [.. _muertos]; } }

    public void Registrar(Liquidacion liquidacion) { lock (_transaccion) _liquidaciones[liquidacion.LiquidacionId] = liquidacion; }

    /// <summary>Aprobar + encolar, juntos. No llama a la pasarela.</summary>
    public Resultado Aprobar(int liquidacionId, string persona)
    {
        lock (_transaccion)
        {
            if (!_liquidaciones.TryGetValue(liquidacionId, out var liquidacion)) return Resultado.Falla($"No existe la liquidación {liquidacionId}.");
            var orden = liquidacion.Aprobar(persona);
            if (!orden.Exito) return Resultado.Falla(orden.Error!);
            _pendientes.Add((orden.Valor!, 0));
            return Resultado.Ok();
        }
    }

    /// <summary>La vuelta posterior: intenta pagar cada orden pendiente. Seguro de correr muchas veces.</summary>
    public async Task<int> ProcesarBandejaAsync(CancellationToken ct = default)
    {
        List<(OrdenDePago Orden, int Intentos)> lote;
        lock (_transaccion) lote = [.. _pendientes];

        var pagadas = 0;
        foreach (var (orden, intentos) in lote)
        {
            var r = await pasarela.TransferirAsync(orden, ct);
            lock (_transaccion)
            {
                _pendientes.RemoveAll(p => p.Orden == orden);
                if (r.Exito)
                {
                    var liquidacion = _liquidaciones[orden.LiquidacionId];
                    var yaEstaba = liquidacion.Estado == EstadoLiquidacion.Pagada;
                    liquidacion.MarcarPagada(r.Valor!);
                    if (!yaEstaba)
                    {
                        libro.Registrar(new Movimiento(orden.VendedorId, orden.Monto, $"Pago de la liquidación #{orden.LiquidacionId}", r.Valor!));
                        pagadas++;
                    }
                }
                else if (intentos + 1 >= MaxIntentos)
                    _muertos.Add((orden, $"{intentos + 1} intentos: {r.Error}"));
                else
                    _pendientes.Add((orden, intentos + 1));
            }
        }
        return pagadas;
    }
}
