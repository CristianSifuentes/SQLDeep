using Musa.Contratos;
using System.Globalization;

namespace Musa.Plataforma;

/// <summary>Salida de consola con colores. Un solo lugar para el "cómo se ve" (cohesión).</summary>
public static class Ui
{
    private static readonly Lock Candado = new();

    public static void Encabezado(string texto) =>
        Escribir(ConsoleColor.Cyan, $"\n══ {texto} {new string('═', Math.Max(3, 66 - texto.Length))}");

    public static void Concepto(string idea, string analogia)
    {
        Escribir(ConsoleColor.White, $"  Idea:     {idea}");
        Escribir(ConsoleColor.DarkCyan, $"  Analogía: {analogia}");
    }

    public static void Paso(string texto) => Escribir(ConsoleColor.White, $"\n▸ {texto}");
    public static void Info(string texto) => Escribir(ConsoleColor.Gray, $"   {texto}");
    public static void Ok(string texto) => Escribir(ConsoleColor.Green, $"   ✓ {texto}");
    public static void Mal(string texto) => Escribir(ConsoleColor.Red, $"   ✗ {texto}");
    public static void Hormona(string texto) => Escribir(ConsoleColor.Magenta, $"   ⚡ {texto}");
    public static void Nota(string texto) => Escribir(ConsoleColor.DarkYellow, $"   💡 {texto}");

    public static void Entrevista(string pregunta, string respuesta)
    {
        Escribir(ConsoleColor.Yellow, $"\n  🎤 Entrevista: {pregunta}");
        Escribir(ConsoleColor.DarkYellow, $"     Responde:  {respuesta}");
    }

    public static string Dinero(decimal monto) => monto.ToString("$#,##0.00", CultureInfo.InvariantCulture);

    /// <summary>La moneda base se sigue viendo como siempre ("$873.97"); cualquier otra se nombra ("140,000.00 CLP").</summary>
    public static string Dinero(Contratos.Dinero d) => d.Moneda == Contratos.Dinero.MonedaBase ? Dinero(d.Monto) : d.ToString();

    private static void Escribir(ConsoleColor color, string texto)
    {
        lock (Candado) // varios hilos (bus, Rx, Parallel) escriben a la vez
        {
            var previo = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(texto);
            Console.ForegroundColor = previo;
        }
    }
}
