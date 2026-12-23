using System.Buffers;
using System.Diagnostics;
using System.Runtime;
using Microsoft.EntityFrameworkCore;
using Musa.Catalogo.Contracts;
using Musa.Consultas.Application;
using Musa.Messaging;
using Musa.Persistencia;

namespace Musa.Api;

public sealed record CelulaDelMapa(string Nombre, string Tipo, string[] Tablas, string Membrana, string[] Libera, string[] Recibe, string Ruta);

public sealed record SignosVitales(
    TimeSpan Vida, int Recolecciones0, int Recolecciones1, int Recolecciones2, long HeapBytes, long AsignadoTotalBytes,
    long LohBytes, long PohBytes, long FragmentadoBytes, double PausaGcPct, bool GcDeServidor, string LatenciaGc,
    long MemoriaDelProcesoBytes, int HilosDelPool, long TrabajoPendiente, long ComandosSql, long HormonasObservadas, double[]? CargaPromedio);

/// <summary>Lo que es del organismo entero y no de una célula: el mapa, los signos vitales, el microscopio y los experimentos.</summary>
internal static class EndpointsOrganismo
{
    private static readonly long Nacimiento = Stopwatch.GetTimestamp();

    public static IReadOnlyList<CelulaDelMapa> Mapa { get; } =
    [
        new("Organización", "procariota", ["Paises", "Sucursales", "Empleados"], "— (el ribosoma sintetiza su CRUD)", ["CelulaModificada"], [], "/api/organizacion"),
        new("Clientes", "procariota", ["TiposCliente", "Clientes"], "— (el ribosoma sintetiza su CRUD)", ["CelulaModificada"], [], "/api/clientes"),
        new("Catálogo", "eucariota", ["Categorias", "Productos"], "ICatalogoApi: obtener, reservar, liberar", ["PrecioActualizado", "StockAgotado", "ObraCatalogada", "CelulaModificada"], [], "/api/catalogo"),
        new("Ventas", "eucariota", ["Pedidos", "DetallePedidos"], "— (usa la membrana de Catálogo)", ["PedidoCreado", "PedidoEstadoCambiado"], [], "/api/pedidos"),
        new("Notificaciones", "procariota", [], "— (solo receptores)", [], ["PedidoCreado", "PedidoEstadoCambiado", "StockAgotado", "PrecioActualizado"], "/api/notificaciones"),
        new("Consultas", "lectura", ["las 9, solo lectura"], "IMusaLectura (IQueryable)", [], [], "/api/consultas"),
    ];

    public static void MapOrganismo(this IEndpointRouteBuilder app)
    {
        Nativo.RegistrarResolvedor();
        var g = app.MapGroup("/api/organismo").WithTags("Organismo");

        g.MapGet("/mapa", () => Mapa).WithSummary("Las células, sus tablas, su membrana y las hormonas que liberan y reciben");

        g.MapGet("/signos-vitales", (Microscopio microscopio) =>
            {
                var gc = GC.GetGCMemoryInfo();
                return new SignosVitales(
                    Stopwatch.GetElapsedTime(Nacimiento),
                    GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2),
                    GC.GetTotalMemory(forceFullCollection: false), GC.GetTotalAllocatedBytes(),
                    gc.GenerationInfo.Length > 3 ? gc.GenerationInfo[3].SizeAfterBytes : 0,   // [3] = Large Object Heap
                    gc.GenerationInfo.Length > 4 ? gc.GenerationInfo[4].SizeAfterBytes : 0,   // [4] = Pinned Object Heap
                    gc.FragmentedBytes, gc.PauseTimePercentage, GCSettings.IsServerGC, GCSettings.LatencyMode.ToString(),
                    Environment.WorkingSet, ThreadPool.ThreadCount, ThreadPool.PendingWorkItemCount,
                    Electrocardiograma.Total, microscopio.Observadas, Nativo.CargaPromedio());
            })
         .WithSummary("Recolector de basura (generaciones, LOH, pausas), hilos, comandos SQL, hormonas y carga del sistema (P/Invoke)");

        // SERVER-SENT EVENTS (.NET 10): una respuesta HTTP que no termina; cada hormona sale como «event: hormona».
        g.MapGet("/hormonas", (Microscopio microscopio, CancellationToken ct) =>
                TypedResults.ServerSentEvents(microscopio.MirarAsync(ct), eventType: "hormona"))
         .WithSummary("El microscopio: las hormonas en vivo (text/event-stream). Ábrelo y crea un pedido");
        g.MapGet("/hormonas/recientes", (Microscopio microscopio) => microscopio.Recientes)
         .WithSummary("Las últimas 50 hormonas");

        g.MapGet("/experimentos", () => Experimentos.Todos)
         .WithSummary("Los ejercicios que ESCRIBEN (70–78, 89, 95, 99) y qué caso de uso de qué célula los resuelve");

        g.MapPost("/experimentos/concurrencia", ExperimentoDeConcurrenciaAsync)
         .WithSummary("Ejercicio 95 en vivo: N compradores reservan 1 unidad A LA VEZ. Nunca hay sobreventa. Al final se devuelve todo")
         .WithDescription("?productoId=14&compradores=20 (la obra 14 tiene poco stock).");

        g.MapGet("/experimentos/memoria", ExperimentoDeMemoria)
         .WithSummary("new byte[100_000] (va al Large Object Heap) contra ArrayPool<byte>.Shared.Rent: bytes asignados de cada uno");
    }

    /// <summary>
    /// Cada comprador usa su PROPIO scope de DI (su propio DbContext: un DbContext no es seguro entre hilos). SemaphoreSlim
    /// es un MAMPARO (bulkhead): como mucho 8 a la vez, para no agotar el pool de conexiones. Interlocked cuenta sin lock.
    /// </summary>
    private static async Task<IResult> ExperimentoDeConcurrenciaAsync(int? productoId, int? compradores, IServiceScopeFactory scopes, IMusaLectura db, CancellationToken ct)
    {
        var id = productoId ?? 14;
        var n = Math.Clamp(compradores ?? 20, 2, 100);
        async Task<int?> StockAsync() => await db.Productos.Where(p => p.ProductoId == id).Select(p => (int?)p.Stock).FirstOrDefaultAsync(ct);
        if (await StockAsync() is not int antes) return Results.Problem(statusCode: 404, title: "Obra.NoEncontrada", detail: $"No existe la obra {id}.");

        using var mamparo = new SemaphoreSlim(8);
        int vendidas = 0, rechazadas = 0;
        var reloj = Stopwatch.StartNew();
        await Task.WhenAll(Enumerable.Range(0, n).Select(async _ =>
        {
            await mamparo.WaitAsync(ct);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var catalogo = scope.ServiceProvider.GetRequiredService<ICatalogoApi>();
                var r = await catalogo.ReservarAsync([new LineaAReservar(id, 1)], ct);
                Interlocked.Increment(ref r.EsExito ? ref vendidas : ref rechazadas);   // ref condicional (C# 7.2)
            }
            finally
            {
                mamparo.Release();
            }
        }));
        reloj.Stop();
        var alTerminar = await StockAsync() ?? 0;

        // Es un SIMULACRO: lo vendido vuelve al stock (la misma compensación que usa Ventas).
        await using (var scope = scopes.CreateAsyncScope())
            if (vendidas > 0) await scope.ServiceProvider.GetRequiredService<ICatalogoApi>().LiberarAsync([new LineaAReservar(id, vendidas)], CancellationToken.None);

        return Results.Ok(new
        {
            ProductoId = id, Compradores = n, StockAntes = antes, Vendidas = vendidas, Rechazadas = rechazadas,
            StockAlTerminar = alTerminar, StockRestaurado = await StockAsync(), HuboSobreventa = vendidas > antes || alTerminar < 0,
            Milisegundos = reloj.ElapsedMilliseconds,
        });
    }

    private static IResult ExperimentoDeMemoria()
    {
        const int Tamano = 100_000, Veces = 20;   // > 85 000 bytes: el umbral del Large Object Heap

        var antes = GC.GetAllocatedBytesForCurrentThread();
        var lohAntes = GC.CollectionCount(2);
        for (var i = 0; i < Veces; i++)
        {
            var arreglo = new byte[Tamano];       // cada uno, un objeto NUEVO en el LOH (que solo se limpia en una recolección gen 2)
            arreglo[0] = 1;
            GC.KeepAlive(arreglo);
        }
        var conNew = GC.GetAllocatedBytesForCurrentThread() - antes;

        antes = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Veces; i++)
        {
            var prestado = ArrayPool<byte>.Shared.Rent(Tamano);   // el mismo arreglo, una y otra vez
            prestado[0] = 1;
            ArrayPool<byte>.Shared.Return(prestado);
        }
        var conPool = GC.GetAllocatedBytesForCurrentThread() - antes;

        return Results.Ok(new
        {
            Veces, BytesPorArreglo = Tamano, BytesConNew = conNew, BytesConArrayPool = conPool,
            RecoleccionesGen2Durante = GC.CollectionCount(2) - lohAntes,
            Explicacion = "new asigna 20 arreglos en el LOH (~2 MB). ArrayPool crea UNO la primera vez (de 131 072 bytes: redondea " +
                          "a su cubo de potencia de 2) y lo reutiliza las 19 restantes. " +
                          "El Cursor del ribosoma y el electrocardiograma siguen la misma idea con stackalloc y ArrayPool.",
        });
    }
}
