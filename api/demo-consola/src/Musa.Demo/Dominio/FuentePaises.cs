namespace Musa.Demo.Dominio;

// Escena 15 · entes externos (DC15). El dominio declara QUÉ necesita saber de un país, en NUESTRO idioma:
// "Continente" con los valores de la tabla Paises ("América del Sur"), no la "subregion" de un proveedor.
// Las monedas preparan R7 (Dinero con moneda).

public sealed record DatosPais(string CodigoPais, string Nombre, string Continente, IReadOnlyList<string> Monedas, string Origen);

/// <summary>
/// Puerto. Lo implementan los datos importados (Datos/) y cualquier ente externo (Salida/).
/// Nunca lanza por culpa del proveedor: una caída, un cambio de contrato o un dato sin traducción son un Resultado.Falla.
/// </summary>
public interface IFuentePaises
{
    string Nombre { get; }
    Task<Resultado<DatosPais>> ObtenerAsync(string codigoPais, CancellationToken ct = default);
}
