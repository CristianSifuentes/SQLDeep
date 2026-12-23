namespace Musa.Demo.Dominio;

// Composición sobre herencia.
// ✗ Herencia: EnvioPintura → EnvioPinturaFragil → EnvioPinturaFragilInternacionalConSeguro… (explosión de clases)
// ✓ Composición: el cotizador TIENE una lista de cargos pequeños, y cada uno decide si aplica.

// Escena 26 · R15: los montos fijos dicen su moneda (Umbral). El cotizador trabaja sobre Producto.Precio, que está en la
// moneda base, así que cotizar en otra moneda se rechaza con nombre: falta la tarifa en esa moneda (G11), no un decimal.
public static class TarifasEnvio
{
    public static readonly Umbral Base = Umbral.EnBase("Envío base", 15m);
    public static readonly Umbral MinimoFragil = Umbral.EnBase("Embalaje frágil, mínimo", 10m);
    public static readonly Umbral SeguroDesde = Umbral.EnBase("Seguro de obra, desde", 500m);
    public static readonly Umbral Certificado = Umbral.EnBase("Certificado de autenticidad", 25m);
    public static readonly Umbral Internacional = Umbral.EnBase("Envío internacional", 40m);
}

/// <summary>Escena 39: Capacidades (opcional, al final) las agrega el cotizador a partir de la categoría; las reglas preguntan Tiene(...).</summary>
public sealed record ContextoEnvio(Producto Producto, Pais PaisSucursal, Pais PaisCliente, IReadOnlySet<string>? Capacidades = null)
{
    public bool Tiene(string capacidad) => Capacidades?.Contains(capacidad)
        ?? throw new InvalidOperationException("El contexto no tiene capacidades: las agrega CotizadorEnvio (error de programación).");
}

public interface ICargoEnvio
{
    string Nombre { get; }
    bool Aplica(ContextoEnvio c);
    decimal Calcular(ContextoEnvio c);
}

public sealed class EnvioBase : ICargoEnvio
{
    public string Nombre => "Envío base";
    public bool Aplica(ContextoEnvio c) => true;
    public decimal Calcular(ContextoEnvio c) => TarifasEnvio.Base.Base;
}

public sealed class EmbalajeFragil : ICargoEnvio
{
    public string Nombre => "Embalaje frágil (4 %, mín. $10)";
    public bool Aplica(ContextoEnvio c) => c.Tiene(Capacidad.Fragil); // antes: [1, 2, 5].Contains(CategoriaId)
    public decimal Calcular(ContextoEnvio c) => Math.Max(TarifasEnvio.MinimoFragil.Base, Math.Round(c.Producto.Precio * 0.04m, 2));
}

public sealed class SeguroDeObra : ICargoEnvio
{
    public string Nombre => "Seguro de obra (1.5 % si vale ≥ $500)";
    public bool Aplica(ContextoEnvio c) => c.Producto.Precio >= TarifasEnvio.SeguroDesde.Base;
    public decimal Calcular(ContextoEnvio c) => Math.Round(c.Producto.Precio * 0.015m, 2);
}

public sealed class CertificadoAutenticidad : ICargoEnvio
{
    public string Nombre => "Certificado de autenticidad";
    public bool Aplica(ContextoEnvio c) => c.Tiene(Capacidad.Original); // antes: [1, 2, 3].Contains(CategoriaId)
    public decimal Calcular(ContextoEnvio c) => TarifasEnvio.Certificado.Base;
}

public sealed class EnvioInternacional : ICargoEnvio
{
    public string Nombre => "Envío internacional";
    public bool Aplica(ContextoEnvio c) => c.PaisSucursal.PaisId != c.PaisCliente.PaisId;
    public decimal Calcular(ContextoEnvio c) => TarifasEnvio.Internacional.Base;
}

public sealed class CotizadorEnvio(IEnumerable<ICargoEnvio> cargos, CapacidadesPorCategoria? capacidades = null)
{
    private readonly CapacidadesPorCategoria _capacidades = capacidades ?? CapacidadesPorCategoria.DeHoy;

    public IReadOnlyList<(string Cargo, decimal Monto)> Cotizar(ContextoEnvio contexto)
    {
        var c = contexto.Capacidades is null ? contexto with { Capacidades = _capacidades.De(contexto.Producto.CategoriaId) } : contexto;
        return cargos.Where(cargo => cargo.Aplica(c))
                     .Select(cargo => (cargo.Nombre, cargo.Calcular(c)))
                     .ToList();
    }

    /// <summary>La misma cotización, con la moneda dicha. Hoy solo existe en la moneda base: en otra, falla con el motivo.</summary>
    public Resultado<IReadOnlyList<(string Cargo, Dinero Monto)>> Cotizar(ContextoEnvio contexto, string moneda) =>
        moneda == Dinero.MonedaBase
            ? Resultado<IReadOnlyList<(string Cargo, Dinero Monto)>>.Ok([.. Cotizar(contexto).Select(c => (c.Cargo, Dinero.EnBase(c.Monto)))])
            : Resultado<IReadOnlyList<(string Cargo, Dinero Monto)>>.Falla(
                $"El envío se cotiza sobre precios en {Dinero.MonedaBase}: en {moneda} faltan la tarifa y el precio en esa moneda (G11).");
}
