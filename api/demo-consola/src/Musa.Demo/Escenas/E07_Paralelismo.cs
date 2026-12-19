using System.Diagnostics;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E07_Paralelismo(ILectorCatalogo catalogo) : IEscena
{
    private const int Lineas = 1_000_000;
    private static readonly decimal[] TiposDeCambio = [1m, 0.94m, 0.79m, 17.1m, 950m, 1020m, 3.7m, 4150m, 5.6m, 36.5m];

    public int Numero => 7;
    public string Titulo => "Asíncrono vs. paralelo: E/S vs. CPU";
    public string Idea => "Asíncrono = esperar sin bloquear (E/S). Paralelo = repartir cálculo entre núcleos (CPU).";
    public string Analogia => "Asíncrono: una célula espera una hormona sin detenerse. Paralelo: un tejido de muchas células trabajando a la vez.";
    public (string, string) Entrevista => (
        "¿Usarías Task.Run para llamar a la base de datos en ASP.NET Core?",
        "No: la base de datos es E/S y ya tiene API async; Task.Run solo movería la espera a otro hilo del pool. "
        + "Task.Run/Parallel son para trabajo de CPU, como recalcular millones de líneas.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var productos = (await catalogo.ProductosAsync(ct)).ToArray(); // E/S → await

        Ui.Paso($"Simulación de cierre anual: recalcular {Lineas:N0} líneas en {TiposDeCambio.Length} monedas con IVA y redondeo (CPU)");

        Secuencial(productos, 10_000); Paralelo(productos, ct, 10_000); // calentamiento: que el JIT no ensucie la medición

        var reloj = Stopwatch.StartNew();
        var secuencial = await Task.Run(() => Secuencial(productos), ct); // Task.Run: saca el cálculo del hilo que llama
        var tSecuencial = reloj.ElapsedMilliseconds;
        Ui.Info($"Secuencial (un núcleo):         {tSecuencial,6} ms · total {Ui.Dinero(secuencial)}");

        reloj.Restart();
        var paralelo = Paralelo(productos, ct);
        var tParalelo = reloj.ElapsedMilliseconds;
        Ui.Ok($"Parallel.For ({Environment.ProcessorCount} núcleos):        {tParalelo,6} ms · total {Ui.Dinero(paralelo)}");
        Ui.Info($"Mismo resultado: {secuencial == paralelo} · {(double)tSecuencial / Math.Max(1, tParalelo):0.0}× más rápido");

        Ui.Paso("Errores comunes");
        Ui.Mal("Parallel.ForEach(pedidos, async p => await …)   // async void encubierto: no espera nada");
        Ui.Mal("total += x dentro de Parallel.For              // condición de carrera: usa acumuladores locales");
        Ui.Mal("await Task.Run(() => db.Query())               // para E/S usa la API async, no un hilo prestado");
    }

    private static decimal CalcularLinea(int i, Producto[] productos)
    {
        var p = productos[i % productos.Length];
        var cantidad = 1 + i % 3;
        var neto = Math.Round(p.Precio * cantidad * 1.16m, 2); // IVA 16 %
        var suma = 0m;
        foreach (var tc in TiposDeCambio)                      // el mismo importe en 10 monedas
            suma += Math.Round(neto * tc, 2) / tc;
        return Math.Round(suma, 2);
    }

    private static decimal Secuencial(Producto[] productos, int lineas = Lineas)
    {
        var total = 0m;
        for (var i = 0; i < lineas; i++) total += CalcularLinea(i, productos);
        return total;
    }

    private static decimal Paralelo(Producto[] productos, CancellationToken ct, int lineas = Lineas)
    {
        var total = 0m;
        var candado = new Lock();
        Parallel.For(0, lineas, new ParallelOptions { CancellationToken = ct },
            () => 0m,                                                    // acumulador local de cada hilo
            (i, _, local) => local + CalcularLinea(i, productos),
            local => { lock (candado) total += local; });                // se juntan al final, una vez por hilo
        return total;
    }
}
