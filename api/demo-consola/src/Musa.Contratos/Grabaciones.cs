namespace Musa.Contratos;

/// <summary>
/// Escena 33/36 · los cuerpos grabados de cada versión del contrato (v0 = lo que publicaba la escena 30; v1 = referencia del
/// escritor). Viajan con el contrato porque cualquier consumidor, en cualquier proceso, debe poder probar que los entiende.
/// </summary>
public static class Grabaciones
{
    public static string Leer(string archivo)
    {
        using var flujo = typeof(Grabaciones).Assembly.GetManifestResourceStream($"Grabaciones.{archivo}")
                          ?? throw new InvalidOperationException($"No existe la grabación {archivo}.");
        using var lector = new StreamReader(flujo);
        return lector.ReadToEnd();
    }
}
