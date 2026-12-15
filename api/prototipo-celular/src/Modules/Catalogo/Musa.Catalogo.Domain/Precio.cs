using Musa.SharedKernel;

namespace Musa.Catalogo.Domain;

/// Value object: un precio inválido no puede existir (tu CHECK (precio >= 0) del script SQL).
public sealed record Precio
{
    private Precio(decimal valor) => Valor = valor;

    public decimal Valor { get; }

    public static Result<Precio> Crear(decimal valor) =>
        valor < 0
            ? CatalogoErrores.PrecioNegativo
            : new Precio(decimal.Round(valor, 2));
}
