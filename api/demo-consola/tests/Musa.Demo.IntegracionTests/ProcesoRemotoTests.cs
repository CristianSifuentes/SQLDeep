using System.Collections.Concurrent;
using System.Diagnostics;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Escena 32 · un receptor en OTRO proceso de verdad: la prueba lanza Musa.Notificaciones con `dotnet`, le da el broker
/// del contenedor y publica desde aquí. Lo único que comparten los dos procesos es RabbitMQ.
/// </summary>
public sealed class ProcesoRemotoTests(RabbitMqReal rabbit) : IClassFixture<RabbitMqReal>
{
    private static string RutaDelProceso()
    {
        // tests/Musa.Demo.IntegracionTests/bin/<conf>/net10.0 → src/Musa.Notificaciones/bin/<conf>/net10.0
        var aqui = AppContext.BaseDirectory;
        var ruta = aqui.Replace(Path.Combine("tests", "Musa.Demo.IntegracionTests"), Path.Combine("src", "Musa.Notificaciones"));
        return Path.Combine(ruta, "Musa.Notificaciones.dll");
    }

    [FactConDocker]
    public async Task Notificaciones_en_otro_proceso_recibe_lo_que_publica_este_y_una_sola_vez()
    {
        var amqp = rabbit.Contenedor.GetConnectionString();
        var salida = new ConcurrentQueue<string>();
        var inicio = new ProcessStartInfo("dotnet", $"\"{RutaDelProceso()}\"")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
            Environment = { ["MUSA_BUS"] = amqp },
        };
        using var proceso = Process.Start(inicio)!;
        proceso.OutputDataReceived += (_, e) => { if (e.Data is not null) salida.Enqueue(e.Data); };
        proceso.ErrorDataReceived += (_, e) => { if (e.Data is not null) salida.Enqueue("ERR " + e.Data); };
        proceso.BeginOutputReadLine();
        proceso.BeginErrorReadLine();
        try
        {
            await Esperar(() => salida.Any(l => l.Contains("escuchando en otro proceso")), salida);

            await using var bus = await BusRabbitMq.ConectarAsync(new Uri(amqp));
            var evento = new PedidoCreado(951, 8, 120m);
            await bus.PublicarAsync(evento);
            await bus.PublicarAsync(evento); // el mismo hecho, dos veces

            await Esperar(() => salida.Any(l => l.Contains("ignoró un duplicado")), salida);
            Assert.Single(salida, l => l.Contains("Notificaciones ← PedidoCreado #951"));
            Assert.Contains(salida, l => l.Contains("[Email] cliente 8") && l.Contains("#951"));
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
        Assert.Fail("El proceso remoto no respondió a tiempo. Su salida:\n" + string.Join("\n", salida));
    }
}
