namespace Musa.SharedKernel;

public enum TipoError { Validacion, NoEncontrado, Conflicto }

/// Error como valor (idea de SmartPOS): el "nos quedamos sin pan" del café de Kay.
public sealed record Error(string Codigo, string Descripcion, TipoError Tipo)
{
    public static Error Validacion(string codigo, string descripcion) => new(codigo, descripcion, TipoError.Validacion);
    public static Error NoEncontrado(string codigo, string descripcion) => new(codigo, descripcion, TipoError.NoEncontrado);
    public static Error Conflicto(string codigo, string descripcion) => new(codigo, descripcion, TipoError.Conflicto);
}
