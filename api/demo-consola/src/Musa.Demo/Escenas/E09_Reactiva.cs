using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Musa.Demo.Datos;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed record VentaEnVivo(int Numero, string Producto, int Cantidad, decimal Total);

/// <summary>Un IObserver&lt;T&gt; escrito a mano: los tres mensajes que puede recibir un receptor.</summary>
public sealed class ObservadorVentasGrandes : IObserver<VentaEnVivo>
{
    public void OnNext(VentaEnVivo v) => Ui.Hormona($"Venta grande #{v.Numero}: {v.Cantidad} × {v.Producto} = {Ui.Dinero(v.Total)}");
    public void OnError(Exception error) => Ui.Mal($"El flujo falló: {error.Message}");
    public void OnCompleted() => Ui.Info("Observador de ventas grandes: fin del flujo.");
}

public sealed class E09_Reactiva(ILectorCatalogo catalogo) : IEscena
{
    public int Numero => 9;
    public string Titulo => "Programación reactiva con Rx.NET";
    public string Idea => "Los eventos son un flujo en el tiempo; se filtran y transforman con operadores, como LINQ.";
    public string Analogia => "Un receptor que no responde a cada molécula, sino a la concentración en el tiempo (umbral, ritmo).";
    public (string, string) Entrevista => (
        "¿Diferencia entre IEnumerable<T> e IObservable<T>?",
        "IEnumerable es pull: yo pido el siguiente. IObservable es push: el flujo me avisa (OnNext/OnError/OnCompleted). "
        + "Rx da operadores con tiempo (Throttle, Buffer) que LINQ no tiene.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var productos = (await catalogo.ProductosAsync(ct)).Where(p => p.ProductoId < 40).ToArray();

        Ui.Paso("Flujo de ventas en vivo: una venta cada 100 ms");
        var ventas = Observable.Interval(TimeSpan.FromMilliseconds(100))
            .Take(15)
            .Select(i =>
            {
                var p = productos[(int)(i * 7 % productos.Length)];
                var cantidad = 1 + (int)(i % 3);
                return new VentaEnVivo((int)i + 1, p.NombreProducto, cantidad, p.Precio * cantidad);
            })
            .Publish(); // un solo flujo compartido por varios suscriptores

        using var grandes = ventas.Where(v => v.Total >= 1000m).Subscribe(new ObservadorVentasGrandes());
        using var ventanas = ventas.Buffer(TimeSpan.FromMilliseconds(500))
            .Where(lote => lote.Count > 0)
            .Subscribe(lote => Ui.Info($"Ventana de 0.5 s: {lote.Count} ventas, {Ui.Dinero(lote.Sum(v => v.Total))}"));
        var acumulado = ventas.Scan(0m, (suma, v) => suma + v.Total).LastOrDefaultAsync().ToTask(ct);

        using (ventas.Connect())
            Ui.Ok($"Total acumulado (Scan): {Ui.Dinero(await acumulado)}");

        Ui.Paso("Buscador del catálogo: el cliente escribe rápido; buscamos solo cuando hace una pausa");
        var teclas = new Subject<string>();
        var busquedas = 0;
        using var buscador = teclas
            .Throttle(TimeSpan.FromMilliseconds(300))
            .DistinctUntilChanged()
            .Select(texto => (texto, resultados: productos.Where(p => p.NombreProducto.Contains(texto, StringComparison.OrdinalIgnoreCase))
                                                          .Select(p => p.NombreProducto).ToList()))
            .Subscribe(x =>
            {
                busquedas++;
                Ui.Ok($"Buscar «{x.texto}» → {(x.resultados.Count == 0 ? "sin resultados" : string.Join(", ", x.resultados))}");
            });

        var escritura = new (string Texto, int PausaMs)[]
        {
            ("a", 80), ("ac", 80), ("acu", 80), ("acua", 450),
            ("v", 80), ("va", 80), ("vas", 80), ("vasi", 450),
        };
        foreach (var (texto, pausa) in escritura)
        {
            Ui.Info($"tecla → «{texto}»");
            teclas.OnNext(texto);
            await Task.Delay(pausa, ct);
        }
        teclas.OnCompleted();
        Ui.Nota($"{escritura.Length} teclas → {busquedas} búsquedas. Throttle ahorró {escritura.Length - busquedas} consultas a la base.");
    }
}
