using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.SharedKernel;

namespace Musa.Persistencia;

/// <summary>
/// El SISTEMA INMUNE frente a la base: reconoce las violaciones de restricciones (los «antígenos») y las convierte en
/// errores de negocio. La base es la ÚLTIMA línea de defensa (FK, CHECK, UNIQUE); el dominio es la primera. Si algo se
/// le escapa al dominio, la base lo rechaza y el usuario recibe un 409 o un 400 claro, no un 500 con un stack trace.
///
/// Los números son los del ejercicio 71: 547 = FK o CHECK, 2627/2601 = clave duplicada, 515 = NULL en NOT NULL.
/// </summary>
public static partial class SistemaInmune
{
    public static Error? Reconocer(Exception ex) =>
        BuscarSql(ex) switch
        {
            { Number: 547 } e when e.Message.Contains("CHECK", StringComparison.Ordinal) =>
                Error.Validacion("Base.Check", $"La base rechazó el valor: viola la regla {Restriccion(e)}."),
            { Number: 547 } e when e.Message.Contains("DELETE", StringComparison.Ordinal) =>
                Error.Conflicto("Base.EnUso", $"No se puede borrar: otras filas lo usan ({Restriccion(e)})."),
            { Number: 547 } e =>
                Error.Conflicto("Base.ReferenciaInexistente", $"Una referencia apunta a una fila que no existe ({Restriccion(e)})."),
            { Number: 2627 or 2601 } e =>
                Error.Conflicto("Base.Duplicado", $"Ya existe una fila con ese valor único ({Duplicado(e)})."),
            { Number: 515 } e =>
                Error.Validacion("Base.Requerido", $"Falta un valor obligatorio: {e.Message.Split('\'').ElementAtOrDefault(1) ?? "columna"}."),
            _ => null,
        };

    /// <summary>¿La base no responde? (contenedor apagado, cadena mal escrita): no es culpa del usuario, es un 503.</summary>
    /// Class 20+ = error de conexión; 11001 = host desconocido; 10061 = conexión rechazada; 18456 = login; 4060 = base inexistente.
    public static bool EsBaseInalcanzable(Exception ex) =>
        BuscarSql(ex) is { Class: >= 20 } or { Number: -2 or -1 or 2 or 53 or 4060 or 10061 or 11001 or 18456 };

    /// <summary>El SqlException puede venir envuelto (DbUpdateException → SqlException): se busca en la cadena de causas.</summary>
    private static SqlException? BuscarSql(Exception? ex) => ex switch
    {
        null => null,
        SqlException sql => sql,
        DbUpdateException { InnerException: var inner } => BuscarSql(inner),
        _ => BuscarSql(ex.InnerException),
    };

    // [GeneratedRegex]: el SOURCE GENERATOR escribe el autómata de la expresión regular en compilación. Sin interpretar
    // el patrón en cada arranque y compatible con AOT. El patrón busca el nombre entre comillas: constraint "FK__Pedidos__…".
    [GeneratedRegex("""constraint "(?<nombre>[^"]+)"|constraint '(?<nombre>[^']+)'""", RegexOptions.IgnoreCase)]
    private static partial Regex NombreDeRestriccion();

    [GeneratedRegex(@"duplicate key value is \((?<valor>.*)\)", RegexOptions.IgnoreCase)]
    private static partial Regex ValorDuplicado();

    private static string Restriccion(SqlException e) =>
        NombreDeRestriccion().Match(e.Message) is { Success: true } m ? m.Groups["nombre"].Value : "restricción";

    private static string Duplicado(SqlException e) =>
        ValorDuplicado().Match(e.Message) is { Success: true } m ? m.Groups["valor"].Value : "clave";
}
