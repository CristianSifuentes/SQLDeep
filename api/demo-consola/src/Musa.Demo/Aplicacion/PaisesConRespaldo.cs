using Musa.Demo.Dominio;

namespace Musa.Demo.Aplicacion;

/// <summary>
/// Composición (decorador): pregunta primero a un ente externo y, si falla por lo que sea, responde con el respaldo
/// e indica en Origen por qué. Quien consume IFuentePaises no se entera de que hubo un proveedor caído (R13).
/// </summary>
public sealed class PaisesConRespaldo(IFuentePaises primaria, IFuentePaises respaldo) : IFuentePaises
{
    public string Nombre => $"{primaria.Nombre} con respaldo en {respaldo.Nombre}";

    public async Task<Resultado<DatosPais>> ObtenerAsync(string codigoPais, CancellationToken ct = default)
    {
        var r = await primaria.ObtenerAsync(codigoPais, ct);
        if (r.Exito) return r;

        var plan = await respaldo.ObtenerAsync(codigoPais, ct);
        return plan.Exito
            ? Resultado<DatosPais>.Ok(plan.Valor! with { Origen = $"{respaldo.Nombre} (porque {r.Error})" })
            : Resultado<DatosPais>.Falla($"{r.Error} · y el respaldo tampoco: {plan.Error}");
    }
}
