using System.Collections.Concurrent;
using System.Diagnostics;
using Musa.Demo.Datos;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.IntegracionTests;

/// <summary>Escena 35 · la bandeja de entrada compartida, contra SQL Server real; y dos procesos de Notificaciones que la comparten.</summary>
public sealed class BandejaCompartidaTests(SqlServerReal sql, RabbitMqReal rabbit) : IClassFixture<SqlServerReal>, IClassFixture<RabbitMqReal>
{
    [FactConDocker] // La clave primaria es el árbitro
    public async Task El_primero_entra_el_duplicado_choca_y_olvidar_permite_reintentar()
    {
        IBandejaDeEntrada bandeja = await BandejaDeEntradaSql.CrearAsync(await sql.BaseNuevaAsync());
        var id = Guid.NewGuid();

        Assert.True(await bandeja.PrimeraVezAsync("Notificaciones", id));
        Assert.False(await bandeja.PrimeraVezAsync("Notificaciones", id));
        Assert.True(await bandeja.PrimeraVezAsync("Inventario", id)); // es por receptor
        await bandeja.OlvidarAsync("Notificaciones", id);
        Assert.True(await bandeja.PrimeraVezAsync("Notificaciones", id));
    }

    [FactConDocker] // 50 instancias a la vez con el mismo evento: una sola gana
    public async Task Entre_muchas_instancias_a_la_vez_gana_una()
    {
        var conexion = await sql.BaseNuevaAsync();
        IBandejaDeEntrada bandeja = await BandejaDeEntradaSql.CrearAsync(conexion);
        var id = Guid.NewGuid();

        var r = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(async () => await bandeja.PrimeraVezAsync("Notificaciones", id))));

        Assert.Equal(1, r.Count(x => x));
    }

    [FactConDocker] // Dos procesos de Notificaciones compiten por la cola y comparten la tabla: el duplicado produce UN aviso
    public async Task Dos_procesos_que_comparten_la_bandeja_avisan_una_vez()
    {
        var bandeja = await sql.BaseNuevaAsync();
        await BandejaDeEntradaSql.CrearAsync(bandeja); // la tabla existe antes de que arranquen
        var amqp = rabbit.Contenedor.GetConnectionString();
        var salidas = new[] { new ConcurrentQueue<string>(), new ConcurrentQueue<string>() };
        var procesos = salidas.Select(s => Lanzar(amqp, bandeja, s)).ToList();
        try
        {
            await Esperar(() => salidas.All(s => s.Any(l => l.Contains("escuchando en otro proceso"))), salidas);
            await using var bus = await BusRabbitMq.ConectarAsync(new Uri(amqp));
            var evento = new PedidoCreado(961, 8, 120m);
            int Vistas(ConcurrentQueue<string> s) => s.Count(l => l.Contains("ignoró un duplicado") || l.Contains("Notificaciones ← PedidoCreado #961"));

            // El broker reparte como quiere: se publican copias del MISMO evento hasta que las dos instancias hayan visto alguna.
            var publicadas = 0;
            while (publicadas < 60 && !salidas.All(s => Vistas(s) > 0))
            {
                await bus.PublicarAsync(evento);
                publicadas++;
                await Task.Delay(100);
            }
            await Esperar(() => salidas.Sum(Vistas) == publicadas, salidas); // todas las copias contabilizadas

            Assert.All(salidas, s => Assert.True(Vistas(s) > 0, "Una instancia no recibió ninguna copia: no se probó nada entre procesos."));
            Assert.Equal(1, salidas.Sum(s => s.Count(l => l.Contains("Notificaciones ← PedidoCreado #961"))));
            Assert.Equal(publicadas - 1, salidas.Sum(s => s.Count(l => l.Contains("ignoró un duplicado"))));
        }
        finally
        {
            foreach (var p in procesos) { p.Kill(entireProcessTree: true); await p.WaitForExitAsync(); p.Dispose(); }
        }
    }

    private static Process Lanzar(string amqp, string bandeja, ConcurrentQueue<string> salida)
    {
        var ruta = Path.Combine(AppContext.BaseDirectory.Replace(Path.Combine("tests", "Musa.Demo.IntegracionTests"), Path.Combine("src", "Musa.Notificaciones")), "Musa.Notificaciones.dll");
        var p = Process.Start(new ProcessStartInfo("dotnet", $"\"{ruta}\"")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
            Environment = { ["MUSA_BUS"] = amqp, ["MUSA_BANDEJA"] = bandeja },
        })!;
        p.OutputDataReceived += (_, e) => { if (e.Data is not null) salida.Enqueue(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) salida.Enqueue("ERR " + e.Data); };
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        return p;
    }

    private static async Task Esperar(Func<bool> condicion, ConcurrentQueue<string>[] salidas)
    {
        // 60 s: con varios contenedores pesados vivos (SQL Server, el emulador de Service Bus), arrancar dos procesos tarda más.
        for (var i = 0; i < 600; i++)
        {
            if (condicion()) return;
            await Task.Delay(100);
        }
        Assert.Fail("Los procesos no respondieron a tiempo:\n" + string.Join("\n---\n", salidas.Select(s => string.Join("\n", s))));
    }
}
