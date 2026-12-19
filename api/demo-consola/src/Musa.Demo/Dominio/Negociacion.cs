namespace Musa.Demo.Dominio;

// Escena 23 · "Prix négociés" (Artsper). Una negociación es una CÉLULA nueva, con su propia membrana, como Pedido:
// nadie escribe su estado; solo se le envían mensajes (Ofertar, Contraofertar, Aceptar, Rechazar) y ella decide.
// Caso más simple: comprar a precio de lista es una negociación de CERO rondas, así que nada de lo anterior cambia.

public enum EstadoNegociacion { Abierta, Aceptada, Rechazada, Cerrada }
public enum Parte { Comprador, Vendedor }

/// <summary>Lo que sale de una negociación aceptada: un precio para ESTE cliente y ESTA variante, válido hasta Vence.</summary>
public sealed record AcuerdoDePrecio(int NegociacionId, int ClienteId, int VarianteId, Dinero Precio, DateTimeOffset Vence);

public sealed class Negociacion
{
    private readonly List<(Parte Parte, Dinero Monto, DateTimeOffset Momento)> _propuestas = [];
    private readonly Dinero _piso; // lo mínimo que acepta el vendedor: el sistema lo usa para validar, pero NUNCA lo expone

    public int NegociacionId { get; }
    public int ClienteId { get; }
    public Variante Variante { get; }
    public Dinero PrecioDeLista { get; }
    public DateTimeOffset Vence { get; }
    public int TopeDeRondas { get; }
    public EstadoNegociacion Estado { get; private set; } = EstadoNegociacion.Abierta;
    public AcuerdoDePrecio? Acuerdo { get; private set; }
    public IReadOnlyList<(Parte Parte, Dinero Monto, DateTimeOffset Momento)> Propuestas => _propuestas.AsReadOnly();

    public static readonly TimeSpan VigenciaDelAcuerdo = TimeSpan.FromHours(24);

    private Negociacion(int id, int clienteId, Variante variante, Dinero piso, DateTimeOffset vence, int topeDeRondas)
    {
        NegociacionId = id;
        ClienteId = clienteId;
        Variante = variante;
        PrecioDeLista = new Dinero(variante.Precio, variante.Moneda);
        _piso = piso;
        Vence = vence;
        TopeDeRondas = topeDeRondas;
    }

    public static Resultado<Negociacion> Abrir(int id, int clienteId, Variante variante, Dinero piso, DateTimeOffset ahora,
                                               TimeSpan duracion, int topeDeRondas = 3)
    {
        if (piso.Moneda != variante.Moneda)
            return Resultado<Negociacion>.Falla($"El piso está en {piso.Moneda} y la variante en {variante.Moneda}.");
        if (piso.Monto <= 0 || piso.Monto > variante.Precio)
            return Resultado<Negociacion>.Falla("El piso del vendedor tiene que estar entre 0 y el precio de lista.");
        if (topeDeRondas < 1)
            return Resultado<Negociacion>.Falla("Una negociación necesita al menos una ronda.");
        return Resultado<Negociacion>.Ok(new Negociacion(id, clienteId, variante, piso, ahora + duracion, topeDeRondas));
    }

    private int RondasDelComprador => _propuestas.Count(p => p.Parte == Parte.Comprador);
    private (Parte Parte, Dinero Monto, DateTimeOffset Momento)? Ultima => _propuestas.Count == 0 ? null : _propuestas[^1];
    private Dinero? UltimaDe(Parte parte) => _propuestas.Where(p => p.Parte == parte).Select(p => p.Monto).LastOrDefault();

    /// <summary>El comprador propone. Nunca más que la lista, nunca menos que su oferta anterior, y solo cuando le toca.</summary>
    public Resultado Ofertar(Dinero monto, DateTimeOffset ahora)
    {
        if (Validar(ahora, Parte.Comprador, monto) is { } falla) return falla;
        if (UltimaDe(Parte.Comprador) is { } anterior && monto.Monto < anterior.Monto)
            return Resultado.Falla($"No se retrocede: ya ofreciste {anterior}.");
        if (RondasDelComprador >= TopeDeRondas)
        {
            Estado = EstadoNegociacion.Cerrada; // el sistema corta, como el tope de vueltas
            return Resultado.Falla($"Se alcanzó el tope de {TopeDeRondas} rondas sin acuerdo: la negociación se cerró.");
        }
        _propuestas.Add((Parte.Comprador, monto, ahora));
        return Resultado.Ok();
    }

    /// <summary>El vendedor responde con otro precio: por encima de la oferta, sin pasar la lista ni bajar de su piso.</summary>
    public Resultado Contraofertar(Dinero monto, DateTimeOffset ahora)
    {
        if (Validar(ahora, Parte.Vendedor, monto) is { } falla) return falla;
        if (monto.Monto <= Ultima!.Value.Monto.Monto)
            return Resultado.Falla("Una contraoferta tiene que ser mayor que la oferta que responde.");
        if (monto.Monto < _piso.Monto)
            return Resultado.Falla("La contraoferta está por debajo de lo que el vendedor puede aceptar."); // sin revelar el piso
        if (UltimaDe(Parte.Vendedor) is { } anterior && monto.Monto > anterior.Monto)
            return Resultado.Falla($"No se retrocede: ya contraofertaste {anterior}.");
        _propuestas.Add((Parte.Vendedor, monto, ahora));
        return Resultado.Ok();
    }

    /// <summary>Acepta la última propuesta de la OTRA parte. Si es el vendedor, el sistema valida que no esté bajo su piso.</summary>
    public Resultado<AcuerdoDePrecio> Aceptar(Parte quien, DateTimeOffset ahora)
    {
        if (Expirar(ahora) is { } vencida) return Resultado<AcuerdoDePrecio>.Falla(vencida.Error!);
        if (Estado != EstadoNegociacion.Abierta) return Resultado<AcuerdoDePrecio>.Falla($"La negociación está {Estado}.");
        if (Ultima is not { } ultima || ultima.Parte == quien)
            return Resultado<AcuerdoDePrecio>.Falla("Solo se acepta la última propuesta de la otra parte.");
        if (quien == Parte.Vendedor && ultima.Monto.Monto < _piso.Monto)
            return Resultado<AcuerdoDePrecio>.Falla("Esa oferta está por debajo de lo que el vendedor puede aceptar.");

        Estado = EstadoNegociacion.Aceptada;
        Acuerdo = new AcuerdoDePrecio(NegociacionId, ClienteId, Variante.VarianteId, ultima.Monto, ahora + VigenciaDelAcuerdo);
        return Resultado<AcuerdoDePrecio>.Ok(Acuerdo);
    }

    public Resultado Rechazar(DateTimeOffset ahora)
    {
        if (Estado != EstadoNegociacion.Abierta) return Resultado.Falla($"La negociación está {Estado}.");
        Estado = EstadoNegociacion.Rechazada;
        return Resultado.Ok();
    }

    private Resultado? Validar(DateTimeOffset ahora, Parte quien, Dinero monto)
    {
        if (Expirar(ahora) is { } vencida) return vencida;
        if (Estado != EstadoNegociacion.Abierta) return Resultado.Falla($"La negociación está {Estado}.");
        var toca = Ultima is null ? Parte.Comprador : (Ultima.Value.Parte == Parte.Comprador ? Parte.Vendedor : Parte.Comprador);
        if (quien != toca) return Resultado.Falla($"No es tu turno: le toca al {toca.ToString().ToLowerInvariant()}.");
        if (monto.Moneda != PrecioDeLista.Moneda) return Resultado.Falla($"La negociación es en {PrecioDeLista.Moneda}.");
        if (monto.Monto <= 0 || monto.Monto > PrecioDeLista.Monto)
            return Resultado.Falla($"Una propuesta va entre 0 y el precio de lista ({PrecioDeLista}).");
        return null;
    }

    private Resultado? Expirar(DateTimeOffset ahora)
    {
        if (Estado != EstadoNegociacion.Abierta || ahora < Vence) return null;
        Estado = EstadoNegociacion.Cerrada;
        return Resultado.Falla("La negociación venció sin acuerdo.");
    }
}
