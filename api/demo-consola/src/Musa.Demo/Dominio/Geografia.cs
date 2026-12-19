namespace Musa.Demo.Dominio;

// Glosario (Descubrimiento): el cliente dice "estado", pero ni Chile ni Ecuador tienen estados.
// Chile → Región · Ecuador → Provincia. En el código se llama Subdivision (ISO 3166-2).

/// <summary>Nivel de país inmediatamente inferior: región en Chile, provincia en Ecuador.</summary>
public sealed record Subdivision(int SubdivisionId, int PaisId, string CodigoIso, string Nombre, string Tipo);

/// <summary>Dónde cuenta una venta: el país siempre; la subdivisión solo si la conocemos.</summary>
public sealed record UbicacionVenta(Pais Pais, Subdivision? Subdivision);

// Composición: el reporte no decide con if (pais is "EC" or "CL"); prueba piezas en orden
// y usa la primera que aplica. "Solo Ecuador y Chile" sale de los DATOS (qué países tienen subdivisiones).
public interface IAgrupadorGeografico
{
    bool Aplica(UbicacionVenta ubicacion);
    string Clave(UbicacionVenta ubicacion);
}

public sealed class AgruparPorSubdivision : IAgrupadorGeografico
{
    public bool Aplica(UbicacionVenta u) => u.Subdivision is not null;
    public string Clave(UbicacionVenta u) => $"{u.Pais.CodigoPais} · {u.Subdivision!.Tipo} {u.Subdivision.Nombre} ({u.Subdivision.CodigoIso})";
}

public sealed class AgruparPorPais : IAgrupadorGeografico
{
    public bool Aplica(UbicacionVenta u) => true; // red de seguridad: siempre aplica
    public string Clave(UbicacionVenta u) => $"{u.Pais.CodigoPais} · {u.Pais.NombrePais} (todo el país)";
}
