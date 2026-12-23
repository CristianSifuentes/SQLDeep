using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Musa.Persistencia;

/// <summary>Un latido: un comando que la aplicación mandó a la base.</summary>
public sealed record Latido(string Sql, IReadOnlyList<string> Parametros, double Milisegundos, int? Filas);

/// <summary>
/// El ELECTROCARDIOGRAMA del organismo: registra cada comando SQL que sale de cualquier DbContext, con su duración.
///
/// Usa AsyncLocal&lt;T&gt;: un valor que «viaja» con el flujo asíncrono. Cada await puede continuar en OTRO hilo del
/// ThreadPool, así que un [ThreadStatic] se perdería; AsyncLocal se copia al ExecutionContext y llega a la continuación.
/// Dos peticiones HTTP simultáneas tienen dos registros distintos aunque compartan hilos.
/// </summary>
public static class Electrocardiograma
{
    private static readonly AsyncLocal<List<Latido>?> Registro = new();
    private static long _total;

    /// <summary>Comandos SQL desde que arrancó el proceso (Interlocked: sin lock, seguro entre hilos).</summary>
    public static long Total => Interlocked.Read(ref _total);

    public static DbCommandInterceptor Interceptor { get; } = new Sensor();

    /// <summary>Empieza a grabar en ESTE flujo asíncrono. Al disponer la grabación, se deja de registrar.</summary>
    public static Grabacion Grabar()
    {
        var latidos = new List<Latido>();
        Registro.Value = latidos;
        return new Grabacion(latidos);
    }

    /// <summary>
    /// ref struct no puede vivir en el heap: no se puede guardar en un campo, ni capturar en una lambda, ni cruzar un await.
    /// Pero la grabación SÍ cruza awaits… por eso es una clase: un ref struct aquí no compilaría. Es IDisposable para el using.
    /// </summary>
    public sealed class Grabacion(List<Latido> latidos) : IDisposable
    {
        public IReadOnlyList<Latido> Latidos => latidos;
        public void Dispose() => Registro.Value = null;
    }

    private static void Anotar(DbCommand comando, TimeSpan duracion, int? filas)
    {
        Interlocked.Increment(ref _total);
        var latidos = Registro.Value;
        if (latidos is null) return;
        var parametros = comando.Parameters.Cast<DbParameter>().Select(p => $"{p.ParameterName} = {p.Value}").ToList();
        lock (latidos) latidos.Add(new Latido(comando.CommandText, parametros, Math.Round(duracion.TotalMilliseconds, 2), filas));
    }

    private sealed class Sensor : DbCommandInterceptor
    {
        public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
        {
            Anotar(command, eventData.Duration, null);
            return ValueTask.FromResult(result);      // ValueTask: sin asignar un Task cuando el resultado ya está listo
        }

        public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
        {
            Anotar(command, eventData.Duration, null);
            return result;
        }

        public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            Anotar(command, eventData.Duration, result);
            return ValueTask.FromResult(result);
        }

        public override int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
        {
            Anotar(command, eventData.Duration, result);
            return result;
        }

        public override ValueTask<object?> ScalarExecutedAsync(DbCommand command, CommandExecutedEventData eventData, object? result, CancellationToken cancellationToken = default)
        {
            Anotar(command, eventData.Duration, null);
            return ValueTask.FromResult(result);
        }
    }

    /// <summary>Para medir un bloque sin depender de EF (p. ej., el trabajo en memoria de una consulta híbrida).</summary>
    public static double Medir(long inicio) => Math.Round(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds, 2);
}
