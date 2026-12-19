using System.Collections.Concurrent;
using System.Diagnostics;
using Musa.Plataforma.ServiceBus;

namespace Musa.Demo.IntegracionTests;

/// <summary>Escena 42 · la traza cruza el broker y cruza procesos: el traceparent viaja en los encabezados.</summary>
internal sealed class Tramos : IDisposable
{
    private readonly ActivityListener _oyente;
    public ConcurrentQueue<Activity> Terminados { get; } = new();
    public Tramos()
    {
        _oyente = new ActivityListener
        {
            ShouldListenTo = f => f.Name == Trazas.Nombre,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a => Terminados.Enqueue(a),
        };
        ActivitySource.AddActivityListener(_oyente);
    }
    public void Dispose() => _oyente.Dispose();
}

public sealed class TrazasRabbitMqTests(RabbitMqReal rabbit) : IClassFixture<RabbitMqReal>
{
    [FactConDocker] // Mismo proceso, pero el mensaje pasa por RabbitMQ: el tramo del receptor es hijo del que publicó
    public async Task La_traza_cruza_RabbitMQ()
    {
        using var tramos = new Tramos();
        await using var bus = await BusRabbitMq.ConectarAsync(new Uri(rabbit.Contenedor.GetConnectionString()), prefijo: $"trazas-{Guid.NewGuid():N}");
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) => Task.CompletedTask);

        ActivityTraceId traza;
        using (var raiz = Trazas.Fuente.StartActivity("prueba")!)
        {
            traza = raiz.TraceId;
            await bus.PublicarAsync(new PedidoCreado(961, 8, 10m));
        }
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token);
        await Task.Delay(100); // el tramo del receptor termina justo después de confirmar

        var publicar = Assert.Single(tramos.Terminados, a => a.TraceId == traza && a.Kind == ActivityKind.Producer);
        var recibe = Assert.Single(tramos.Terminados, a => a.TraceId == traza && a.Kind == ActivityKind.Consumer);
        Assert.Equal(publicar.SpanId, recibe.ParentSpanId);
        Assert.Equal("rabbitmq", recibe.GetTagItem("messaging.system"));
    }

    [FactConDocker] // Otro proceso de verdad: Musa.Notificaciones imprime la traza que recibió, y es la de esta prueba
    public async Task La_traza_llega_a_otro_proceso()
    {
        using var tramos = new Tramos();
        var amqp = rabbit.Contenedor.GetConnectionString();
        var salida = new ConcurrentQueue<string>();
        var ruta = Path.Combine(AppContext.BaseDirectory.Replace(Path.Combine("tests", "Musa.Demo.IntegracionTests"), Path.Combine("src", "Musa.Notificaciones")), "Musa.Notificaciones.dll");
        using var proceso = Process.Start(new ProcessStartInfo("dotnet", $"\"{ruta}\"")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, Environment = { ["MUSA_BUS"] = amqp },
        })!;
        proceso.OutputDataReceived += (_, e) => { if (e.Data is not null) salida.Enqueue(e.Data); };
        proceso.BeginOutputReadLine();
        try
        {
            await Esperar(() => salida.Any(l => l.Contains("escuchando en otro proceso")), salida);
            await using var bus = await BusRabbitMq.ConectarAsync(new Uri(amqp));
            ActivityTraceId traza;
            using (var raiz = Trazas.Fuente.StartActivity("prueba")!)
            {
                traza = raiz.TraceId;
                await bus.PublicarAsync(new PedidoCreado(962, 8, 10m));
            }
            await Esperar(() => salida.Any(l => l.Contains($"traza {traza}")), salida);
            Assert.NotEqual(Environment.ProcessId, proceso.Id);
        }
        finally
        {
            proceso.Kill(entireProcessTree: true);
            await proceso.WaitForExitAsync();
        }
    }

    private static async Task Esperar(Func<bool> condicion, ConcurrentQueue<string> salida)
    {
        for (var i = 0; i < 300; i++)
        {
            if (condicion()) return;
            await Task.Delay(100);
        }
        Assert.Fail("No llegó a tiempo. Salida del otro proceso:\n" + string.Join("\n", salida));
    }
}

public sealed class TrazasServiceBusTests(ServiceBusEmulador emulador) : IClassFixture<ServiceBusEmulador>
{
    [FactConDocker] // El traceparent viaja en ApplicationProperties
    public async Task La_traza_cruza_Service_Bus()
    {
        using var tramos = new Tramos();
        await using var bus = await BusServiceBus.ConectarAsync(emulador.Conexion, emulador.ConexionAdministracion, prefijo: $"t{Guid.NewGuid():N}"[..12]);
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) => Task.CompletedTask);

        ActivityTraceId traza;
        using (var raiz = Trazas.Fuente.StartActivity("prueba")!)
        {
            traza = raiz.TraceId;
            await bus.PublicarAsync(new PedidoCreado(963, 8, 10m));
        }
        await bus.EsperarInactivoAsync(new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token);
        await Task.Delay(200);

        var publicar = Assert.Single(tramos.Terminados, a => a.TraceId == traza && a.Kind == ActivityKind.Producer);
        var recibe = Assert.Single(tramos.Terminados, a => a.TraceId == traza && a.Kind == ActivityKind.Consumer);
        Assert.Equal(publicar.SpanId, recibe.ParentSpanId);
    }
}
