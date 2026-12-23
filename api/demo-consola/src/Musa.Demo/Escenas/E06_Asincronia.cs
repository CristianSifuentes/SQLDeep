using System.Diagnostics;
using Musa.Demo.Datos;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E06_Asincronia(ILectorCatalogo catalogo) : IEscena
{
    public int Numero => 6;
    public string Titulo => "Programación asíncrona: async/await, Task.WhenAll, CancellationToken";
    public string Idea => "Mientras esperas E/S (base de datos, red), el hilo queda libre para otra cosa.";
    public string Analogia => "La célula manda una señal y sigue viviendo; no se congela esperando la respuesta.";
    public (string, string) Entrevista => (
        "¿Por qué no usar .Result o .Wait()?",
        "Bloquean un hilo esperando E/S (desperdicio) y en contextos con SynchronizationContext pueden causar "
        + "deadlock. Se usa await de punta a punta; y nunca async void salvo en manejadores de eventos.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso($"Cargar los 7 catálogos · origen: {catalogo.Origen}");

        var reloj = Stopwatch.StartNew();
        await catalogo.PaisesAsync(ct);
        await catalogo.SucursalesAsync(ct);
        await catalogo.EmpleadosAsync(ct);
        await catalogo.TiposClienteAsync(ct);
        await catalogo.ClientesAsync(ct);
        await catalogo.CategoriasAsync(ct);
        await catalogo.ProductosAsync(ct);
        var tSecuencial = reloj.ElapsedMilliseconds;
        Ui.Info($"Uno tras otro (await, await, await…): {tSecuencial,5} ms");

        reloj.Restart();
        Task[] tareas =
        [
            catalogo.PaisesAsync(ct), catalogo.SucursalesAsync(ct), catalogo.EmpleadosAsync(ct),
            catalogo.TiposClienteAsync(ct), catalogo.ClientesAsync(ct), catalogo.CategoriasAsync(ct),
            catalogo.ProductosAsync(ct),
        ];
        await Task.WhenAll(tareas);
        Ui.Ok($"Todas a la vez (Task.WhenAll):        {reloj.ElapsedMilliseconds,5} ms");
        Ui.Nota("Ningún hilo extra: las 7 esperas se solapan. Eso es asincronía, no paralelismo.");
        if (reloj.ElapsedMilliseconds >= tSecuencial)
            Ui.Nota("Aquí no ganó: con una base local cada consulta tarda ~1 ms y abrir 7 conexiones cuesta más. "
                  + "WhenAll rinde cuando la espera es grande (red, nube, APIs externas).");

        Ui.Paso("Cancelación: el cliente cierra la página a los 50 ms");
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TimeSpan.FromMilliseconds(50));
        try
        {
            await catalogo.ProductosAsync(limite.Token);
            Ui.Info("Terminó antes del límite (con SQL Server local puede pasar).");
        }
        catch (OperationCanceledException)
        {
            Ui.Ok("OperationCanceledException: se dejó de esperar y no se gastó más trabajo.");
        }

        Ui.Paso("Errores comunes");
        Ui.Mal("var productos = catalogo.ProductosAsync().Result;   // bloquea un hilo, riesgo de deadlock");
        Ui.Mal("async void Guardar() { … }                          // nadie puede esperar ni capturar su excepción");
        Ui.Ok ("var productos = await catalogo.ProductosAsync(ct);  // await + CancellationToken de punta a punta");
    }
}
