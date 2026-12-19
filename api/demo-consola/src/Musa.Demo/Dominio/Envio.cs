namespace Musa.Demo.Dominio;

// Composición sobre herencia.
// ✗ Herencia: EnvioPintura → EnvioPinturaFragil → EnvioPinturaFragilInternacionalConSeguro… (explosión de clases)
// ✓ Composición: el cotizador TIENE una lista de cargos pequeños, y cada uno decide si aplica.

public sealed record ContextoEnvio(Producto Producto, Pais PaisSucursal, Pais PaisCliente);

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
    public decimal Calcular(ContextoEnvio c) => 15m;
}

public sealed class EmbalajeFragil : ICargoEnvio
{
    private static readonly int[] Fragiles = [1, 2, 5]; // Pintura, Escultura, Cerámica
    public string Nombre => "Embalaje frágil (4 %, mín. $10)";
    public bool Aplica(ContextoEnvio c) => Fragiles.Contains(c.Producto.CategoriaId);
    public decimal Calcular(ContextoEnvio c) => Math.Max(10m, Math.Round(c.Producto.Precio * 0.04m, 2));
}

public sealed class SeguroDeObra : ICargoEnvio
{
    public string Nombre => "Seguro de obra (1.5 % si vale ≥ $500)";
    public bool Aplica(ContextoEnvio c) => c.Producto.Precio >= 500m;
    public decimal Calcular(ContextoEnvio c) => Math.Round(c.Producto.Precio * 0.015m, 2);
}

public sealed class CertificadoAutenticidad : ICargoEnvio
{
    private static readonly int[] Originales = [1, 2, 3]; // Pintura, Escultura, Fotografía
    public string Nombre => "Certificado de autenticidad";
    public bool Aplica(ContextoEnvio c) => Originales.Contains(c.Producto.CategoriaId);
    public decimal Calcular(ContextoEnvio c) => 25m;
}

public sealed class EnvioInternacional : ICargoEnvio
{
    public string Nombre => "Envío internacional";
    public bool Aplica(ContextoEnvio c) => c.PaisSucursal.PaisId != c.PaisCliente.PaisId;
    public decimal Calcular(ContextoEnvio c) => 40m;
}

public sealed class CotizadorEnvio(IEnumerable<ICargoEnvio> cargos)
{
    public IReadOnlyList<(string Cargo, decimal Monto)> Cotizar(ContextoEnvio contexto) =>
        cargos.Where(c => c.Aplica(contexto))
              .Select(c => (c.Nombre, c.Calcular(contexto)))
              .ToList();
}
