namespace Musa.Demo.Dominio;

/// <summary>Respuesta de una célula a un mensaje: aceptado o rechazado por la membrana.</summary>
public readonly record struct Resultado(bool Exito, string? Error)
{
    public static Resultado Ok() => new(true, null);
    public static Resultado Falla(string error) => new(false, error);
}

public readonly record struct Resultado<T>(T? Valor, string? Error)
{
    public bool Exito => Error is null;
    public static Resultado<T> Ok(T valor) => new(valor, null);
    public static Resultado<T> Falla(string error) => new(default, error);
}
