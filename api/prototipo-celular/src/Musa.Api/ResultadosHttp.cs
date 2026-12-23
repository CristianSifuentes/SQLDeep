using Microsoft.AspNetCore.Diagnostics;
using Musa.Persistencia;
using Musa.SharedKernel;

namespace Musa.Api;

/// Sistema inmune del organismo: traduce cualquier Error a ProblemDetails (idea de EasyPOS y jasontaylor).
internal static class ResultadosHttp
{
    public static IResult Problema(Error error) => Results.Problem(
        statusCode: Estado(error.Tipo),
        title: error.Codigo,
        detail: error.Descripcion);

    public static int Estado(TipoError tipo) => tipo switch
    {
        TipoError.Validacion => StatusCodes.Status400BadRequest,
        TipoError.NoEncontrado => StatusCodes.Status404NotFound,
        TipoError.Conflicto => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };

    /// <summary>Result&lt;T&gt; → 200 con el valor, o el problema. Un solo lugar decide cómo se ve un error en HTTP.</summary>
    public static IResult Ok<T>(Result<T> r) => r.EsExito ? Results.Ok(r.Valor) : Problema(r.Error!);
}

/// <summary>
/// La respuesta INMUNE para lo que no es un Result: excepciones. Reconoce los «antígenos» de la base (FK, CHECK, UNIQUE,
/// base caída) y los argumentos inválidos; los convierte en ProblemDetails con un código claro. Lo que no reconoce, lo
/// deja pasar (return false) y termina como 500: un bug de verdad no se debe disfrazar.
/// </summary>
internal sealed class SistemaInmuneHttp(IProblemDetailsService problemas, ILogger<SistemaInmuneHttp> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (estado, titulo, detalle) = ex switch
        {
            _ when SistemaInmune.Reconocer(ex) is { } error => (ResultadosHttp.Estado(error.Tipo), error.Codigo, error.Descripcion),
            _ when SistemaInmune.EsBaseInalcanzable(ex) => (StatusCodes.Status503ServiceUnavailable, "Base.Inalcanzable",
                "La base Musa no responde. ¿Está corriendo el contenedor (docker compose up) y definida MUSA_CONN?"),
            ArgumentOutOfRangeException a => (StatusCodes.Status400BadRequest, "Argumento.FueraDeRango", a.Message),
            _ => (0, "", ""),
        };
        if (estado == 0) return false;
        log.LogWarning("Respuesta inmune {Estado} {Titulo}: {Detalle}", estado, titulo, detalle);
        http.Response.StatusCode = estado;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = ex,
            ProblemDetails = { Status = estado, Title = titulo, Detail = detalle },
        });
    }
}
