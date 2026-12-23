using System.Reflection;
using System.Runtime.InteropServices;

namespace Musa.Api;

/// <summary>
/// Interoperabilidad NATIVA: llamar a la biblioteca de C del sistema operativo. getloadavg(double loadavg[], int n) llena
/// un arreglo de C con la carga promedio de 1, 5 y 15 minutos (lo que muestra «uptime» en la terminal).
///
/// [LibraryImport] (.NET 7+) es el sucesor de [DllImport]: un SOURCE GENERATOR escribe el código de marshalling en
/// compilación (sin generar IL en ejecución, compatible con AOT). El arreglo se crea con stackalloc en la PILA y se pasa
/// su dirección: un puntero (double*), por eso «unsafe».
/// </summary>
internal static unsafe partial class Nativo
{
    private const string LibC = "libc";

    [LibraryImport(LibC, EntryPoint = "getloadavg")]
    private static partial int GetLoadAvg(double* cargas, int n);

    /// <summary>«libc» no es el nombre real en todos lados: en macOS es libSystem; en Linux, libc.so.6. El resolvedor traduce.</summary>
    public static void RegistrarResolvedor() =>
        NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), (nombre, ensamblado, ruta) =>
            nombre != LibC ? IntPtr.Zero
            : OperatingSystem.IsMacOS() && NativeLibrary.TryLoad("/usr/lib/libSystem.dylib", out var mac) ? mac
            : OperatingSystem.IsLinux() && NativeLibrary.TryLoad("libc.so.6", ensamblado, ruta, out var linux) ? linux
            : IntPtr.Zero);

    public static double[]? CargaPromedio()
    {
        if (OperatingSystem.IsWindows()) return null;           // Windows no tiene getloadavg
        try
        {
            double* cargas = stackalloc double[3];                // 24 bytes en la pila: nada para el recolector
            return GetLoadAvg(cargas, 3) == 3 ? [Math.Round(cargas[0], 2), Math.Round(cargas[1], 2), Math.Round(cargas[2], 2)] : null;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }
}
