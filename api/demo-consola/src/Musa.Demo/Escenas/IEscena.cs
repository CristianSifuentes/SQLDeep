namespace Musa.Demo.Escenas;

/// <summary>Cada concepto es una escena. Program.cs no conoce ninguna concreta: las recibe del contenedor.</summary>
public interface IEscena
{
    int Numero { get; }
    string Titulo { get; }
    string Idea { get; }
    string Analogia { get; }
    (string Pregunta, string Respuesta) Entrevista { get; }
    Task EjecutarAsync(CancellationToken ct);
}
