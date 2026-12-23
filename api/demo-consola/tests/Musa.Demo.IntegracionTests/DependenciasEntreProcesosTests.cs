using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Escena 36 · la frontera entre procesos, vigilada. Lo que comparten los procesos de Musa es el contrato (y la plataforma,
/// que no tiene reglas de negocio). Si alguien vuelve a referenciar el demo desde Notificaciones «para reusar una clase», esto
/// se pone rojo. No necesita Docker: lee las referencias de los ensamblados compilados.
/// </summary>
public class DependenciasEntreProcesosTests
{
    private static string[] ReferenciasDeMusa(string rutaDll)
    {
        using var flujo = File.OpenRead(rutaDll);
        using var pe = new PEReader(flujo);
        var meta = pe.GetMetadataReader();
        return [.. meta.AssemblyReferences.Select(h => meta.GetString(meta.GetAssemblyReference(h).Name))
                                          .Where(n => n.StartsWith("Musa.")).Order()];
    }

    private static string Dll(Type tipo) => tipo.Assembly.Location;

    private static string DllDeNotificaciones() =>
        Path.Combine(AppContext.BaseDirectory.Replace(Path.Combine("tests", "Musa.Demo.IntegracionTests"), Path.Combine("src", "Musa.Notificaciones")),
                     "Musa.Notificaciones.dll");

    [Fact] // El contrato no depende de nadie: es lo más estable
    public void El_contrato_no_depende_de_ningun_proyecto_de_Musa() =>
        Assert.Empty(ReferenciasDeMusa(Dll(typeof(PedidoCreado))));

    [Fact] // La plataforma solo conoce el contrato: nada de dominio
    public void La_plataforma_solo_conoce_el_contrato() =>
        Assert.Equal(["Musa.Contratos"], ReferenciasDeMusa(Dll(typeof(BusRabbitMq))));

    [Fact] // El objetivo de la escena: Notificaciones no ve el demo
    public void Notificaciones_depende_solo_del_contrato_y_la_plataforma() =>
        Assert.Equal(["Musa.Contratos", "Musa.Plataforma"], ReferenciasDeMusa(DllDeNotificaciones()));
}
