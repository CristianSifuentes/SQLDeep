namespace Musa.SharedKernel;

/// Respuesta a un mensaje: éxito o un Error. Sin excepciones para casos esperados.
public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }
    public bool EsExito => Error is null;

    public static Result Exito() => new(null);
    public static implicit operator Result(Error error) => new(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _valor;

    private Result(T valor) : base(null) => _valor = valor;
    private Result(Error error) : base(error) { }

    public T Valor => EsExito ? _valor! : throw new InvalidOperationException("Un resultado fallido no tiene valor.");

    public static implicit operator Result<T>(T valor) => new(valor);

    /// <summary>
    /// Para cuando T es una INTERFAZ (IReadOnlyList&lt;…&gt;): C# no permite conversiones implícitas definidas por el
    /// usuario desde o hacia interfaces, así que «return lista;» no compila. Result&lt;T&gt;.De(lista) sí.
    /// </summary>
    public static Result<T> De(T valor) => new(valor);
    public static implicit operator Result<T>(Error error) => new(error);
}
