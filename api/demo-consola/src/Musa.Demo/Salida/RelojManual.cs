namespace Musa.Demo.Salida;

/// <summary>
/// Un reloj que solo avanza cuando se lo pide. Gracias a que todo usa TimeProvider inyectado, "pasaron 16 minutos"
/// se simula en un instante, en la escena y en las pruebas.
/// </summary>
public sealed class RelojManual(DateTimeOffset inicio) : TimeProvider
{
    private DateTimeOffset _ahora = inicio;
    public override DateTimeOffset GetUtcNow() => _ahora;
    public void Avanzar(TimeSpan cuanto) => _ahora += cuanto;
}
