using Musa.SharedKernel;

namespace Musa.Api;

/// Sistema inmune del organismo: traduce cualquier Error a ProblemDetails (idea de EasyPOS y jasontaylor).
internal static class ResultadosHttp
{
    public static IResult Problema(Error error) => Results.Problem(
        statusCode: error.Tipo switch
        {
            TipoError.Validacion => StatusCodes.Status400BadRequest,
            TipoError.NoEncontrado => StatusCodes.Status404NotFound,
            TipoError.Conflicto => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        },
        title: error.Codigo,
        detail: error.Descripcion);
}
