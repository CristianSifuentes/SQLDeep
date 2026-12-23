using System.Buffers;
using System.Buffers.Text;
using System.Text;

namespace Musa.Ribosoma;

/// <summary>
/// El cursor de la paginación keyset: (valor de la columna de orden, id del último visto) → texto Base64Url.
///
/// Escrito para NO generar basura: los bytes se arman en un Span. Si caben en 256 bytes, en la PILA (stackalloc, se
/// libera solo al salir del método); si no, en un arreglo PRESTADO del ArrayPool (se devuelve en el finally). En una API
/// que pagina miles de veces por minuto, evitar esas asignaciones es evitar trabajo del recolector de basura.
/// </summary>
public static class Cursor
{
    private const byte Separador = 0x1F;   // «unit separator» de ASCII: no aparece en texto normal

    public static string Codificar(string valor, int id)
    {
        var maximo = Encoding.UTF8.GetMaxByteCount(valor.Length) + 1 + 11;   // texto + separador + int con signo
        byte[]? prestado = null;
        Span<byte> bufer = maximo <= 256 ? stackalloc byte[256] : (prestado = ArrayPool<byte>.Shared.Rent(maximo));
        try
        {
            var n = Encoding.UTF8.GetBytes(valor, bufer);
            bufer[n++] = Separador;
            Utf8Formatter.TryFormat(id, bufer[n..], out var escritos);      // el número directo a bytes, sin ToString()
            return Base64Url.EncodeToString(bufer[..(n + escritos)]);
        }
        finally
        {
            if (prestado is not null) ArrayPool<byte>.Shared.Return(prestado);
        }
    }

    public static bool TryDecodificar(string cursor, out string valor, out int id)
    {
        (valor, id) = ("", 0);
        var maximo = Base64Url.GetMaxDecodedLength(cursor.Length);
        byte[]? prestado = null;
        Span<byte> bufer = maximo <= 256 ? stackalloc byte[256] : (prestado = ArrayPool<byte>.Shared.Rent(maximo));
        try
        {
            if (Base64Url.DecodeFromChars(cursor, bufer, out _, out var escritos) != OperationStatus.Done) return false;
            ReadOnlySpan<byte> datos = bufer[..escritos];
            var corte = datos.LastIndexOf(Separador);                       // busca en los bytes, sin crear strings
            if (corte < 0 || !Utf8Parser.TryParse(datos[(corte + 1)..], out id, out _)) return false;
            valor = Encoding.UTF8.GetString(datos[..corte]);
            return true;
        }
        finally
        {
            if (prestado is not null) ArrayPool<byte>.Shared.Return(prestado);
        }
    }
}
