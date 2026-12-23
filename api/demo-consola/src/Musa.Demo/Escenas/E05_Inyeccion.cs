using Microsoft.Extensions.DependencyInjection;
using Musa.Demo.Aplicacion;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

// Marcadores para ver los tiempos de vida con un Id corto.
public abstract class Operacion { public string Id { get; } = Guid.NewGuid().ToString()[..8]; }
public sealed class OperacionSingleton : Operacion;
public sealed class OperacionScoped : Operacion;
public sealed class OperacionTransient : Operacion;

public sealed class E05_Inyeccion(IServiceScopeFactory fabricaDeScopes) : IEscena
{
    public int Numero => 5;
    public string Titulo => "Inyección de dependencias y lifetimes";
    public string Idea => "Las clases piden lo que necesitan en el constructor; el contenedor decide qué y cuántas veces crear.";
    public string Analogia => "El torrente sanguíneo reparte nutrientes: la célula no fabrica su glucosa, la recibe.";
    public (string, string) Entrevista => (
        "¿Qué pasa si un Singleton recibe un servicio Scoped?",
        "Es una 'dependencia cautiva': el Scoped queda vivo para siempre dentro del Singleton (p. ej. un DbContext "
        + "compartido entre peticiones). Con ValidateScopes el contenedor lo detecta y lanza excepción.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Dos scopes (piensa: dos peticiones HTTP); en cada uno pedimos cada servicio dos veces");
        for (var peticion = 1; peticion <= 2; peticion++)
        {
            using var scope = fabricaDeScopes.CreateScope();
            var sp = scope.ServiceProvider;
            Ui.Info($"Petición {peticion}:  Singleton {Ids<OperacionSingleton>(sp)}   Scoped {Ids<OperacionScoped>(sp)}   Transient {Ids<OperacionTransient>(sp)}");
        }
        Ui.Nota("Singleton: mismo Id siempre · Scoped: igual dentro de la petición · Transient: nuevo cada vez.");

        Ui.Paso("Cómo están registrados los servicios de Musa (ver Program.cs)");
        Ui.Info("Singleton  ILectorCatalogo, IRepositorioPedidos, IBusDeEventos, Inventario, reglas, cargos");
        Ui.Info("Scoped     ServicioPedidos     (una unidad de trabajo por petición)");
        Ui.Info("Transient  CalculadoraDescuentos (ligera, sin estado)");

        using (var scope = fabricaDeScopes.CreateScope())
        {
            var a = scope.ServiceProvider.GetRequiredService<ServicioPedidos>();
            var b = scope.ServiceProvider.GetRequiredService<ServicioPedidos>();
            Ui.Ok($"ServicioPedidos dentro del mismo scope: ¿misma instancia? {ReferenceEquals(a, b)}");
        }
        return Task.CompletedTask;
    }

    private static string Ids<T>(IServiceProvider sp) where T : Operacion =>
        $"{sp.GetRequiredService<T>().Id}/{sp.GetRequiredService<T>().Id}";
}
