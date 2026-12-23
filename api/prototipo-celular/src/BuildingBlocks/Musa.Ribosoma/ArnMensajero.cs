using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Musa.Ribosoma;

/// <summary>
/// El ARN MENSAJERO de una entidad: lo que el ribosoma necesita leer para sintetizar sus endpoints. Sale del MODELO de EF
/// (IEntityType: columnas, clave, nulos, largos, conversiones), no de reflexión a ciegas: EF ya sabe todo eso de la tabla.
///
/// Se calcula UNA vez por tipo y se guarda en un campo estático de una clase GENÉRICA: ArnMensajero&lt;Pais&gt; y
/// ArnMensajero&lt;Cliente&gt; son tipos distintos con estáticos distintos. Es la caché más rápida que existe: sin
/// diccionario, sin hash, sin lock (el runtime garantiza que el inicializador corre una sola vez).
/// </summary>
internal sealed class ArnMensajero<TEntidad> where TEntidad : class
{
    private static ArnMensajero<TEntidad>? _leido;

    public required IReadOnlyList<IProperty> Propiedades { get; init; }   // en el orden en que se declararon en la clase
    public required IProperty Clave { get; init; }
    public required IReadOnlyList<Campo> Campos { get; init; }

    public static ArnMensajero<TEntidad> Leer(DbContext db) =>
        LazyInitializer.EnsureInitialized(ref _leido, () => Transcribir(db.Model.FindEntityType(typeof(TEntidad))
            ?? throw new InvalidOperationException($"{typeof(TEntidad).Name} no es parte del modelo de {db.GetType().Name}.")));

    private static ArnMensajero<TEntidad> Transcribir(IEntityType tipo)
    {
        var clave = tipo.FindPrimaryKey()?.Properties.SingleOrDefault() is { ClrType: var t } pk && t == typeof(int)
            ? pk
            : throw new InvalidOperationException($"El ribosoma necesita una clave int simple ({tipo.DisplayName()}).");

        // MetadataToken: el número que el compilador le dio a cada propiedad, en el orden del código fuente.
        var propiedades = tipo.GetProperties().Where(p => p.PropertyInfo is not null)
                                              .OrderBy(p => p.PropertyInfo!.MetadataToken)
                                              .ToList();
        return new ArnMensajero<TEntidad>
        {
            Propiedades = propiedades,
            Clave = clave,
            Campos = [.. propiedades.Select(p => new Campo(
                Nombre: JsonNombre(p.Name),
                Tipo: TipoDe(p),
                Requerido: !p.IsNullable && !p.IsPrimaryKey(),
                Largo: p.GetMaxLength(),
                EsClave: p.IsPrimaryKey(),
                Ordenable: EsOrdenable(p),
                Referencia: !p.IsPrimaryKey() && p.Name.EndsWith("Id", StringComparison.Ordinal) ? p.Name[..^2] : null))],
        };
    }

    /// <summary>Una fila como diccionario ordenado. Si la propiedad tiene conversión (Precio → decimal), se aplica.</summary>
    public OrderedDictionary<string, object?> Fila(TEntidad entidad)
    {
        var fila = new OrderedDictionary<string, object?>(Propiedades.Count);
        foreach (var p in Propiedades)
        {
            var valor = p.GetGetter().GetClrValue(entidad);
            fila[JsonNombre(p.Name)] = p.GetValueConverter() is { } conversor && valor is not null ? conversor.ConvertToProvider(valor) : valor;
        }
        return fila;
    }

    public IProperty? Buscar(string nombreJson) =>
        Propiedades.FirstOrDefault(p => string.Equals(JsonNombre(p.Name), nombreJson, StringComparison.OrdinalIgnoreCase));

    public static string JsonNombre(string nombre) => JsonNamingPolicyCamel(nombre);

    private static string JsonNamingPolicyCamel(string s) => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..];

    /// <summary>Solo se ordena (y pagina por keyset) por columnas NOT NULL de tipos comparables y sin conversión.</summary>
    private static bool EsOrdenable(IProperty p) =>
        !p.IsNullable && p.GetValueConverter() is null &&
        p.ClrType is var t && (t == typeof(int) || t == typeof(decimal) || t == typeof(string) || t == typeof(DateTime) || t == typeof(DateOnly));

    private static string TipoDe(IProperty p) => (Nullable.GetUnderlyingType(p.ClrType) ?? p.GetValueConverter()?.ProviderClrType ?? p.ClrType) switch
    {
        var t when t == typeof(string) => "texto",
        var t when t == typeof(int) || t == typeof(long) => "entero",
        var t when t == typeof(decimal) || t == typeof(double) => "decimal",
        var t when t == typeof(DateOnly) => "fecha",
        var t when t == typeof(DateTime) => "fechaHora",
        var t when t == typeof(bool) => "booleano",
        var t => t.Name,
    };

    /// <summary>El valor de la columna de orden como texto invariante, para el cursor (y de vuelta).</summary>
    public static string ATexto(object valor) => valor switch
    {
        DateTime d => d.ToString("O", CultureInfo.InvariantCulture),
        DateOnly d => d.ToString("O", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => valor.ToString() ?? "",
    };

    public static object DesdeTexto(string texto, Type tipo) => tipo switch
    {
        _ when tipo == typeof(string) => texto,
        _ when tipo == typeof(int) => Parsear<int>(texto),
        _ when tipo == typeof(decimal) => Parsear<decimal>(texto),
        _ when tipo == typeof(DateTime) => DateTime.Parse(texto, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
        _ when tipo == typeof(DateOnly) => Parsear<DateOnly>(texto),
        _ => throw new NotSupportedException($"No se puede paginar por una columna {tipo.Name}."),
    };

    /// <summary>
    /// MIEMBROS ESTÁTICOS ABSTRACTOS en interfaces (C# 11): IParsable&lt;T&gt; obliga a T a tener un static Parse.
    /// Un solo método genérico sirve para int, decimal y DateOnly: el compilador elige el Parse de cada tipo.
    /// </summary>
    private static T Parsear<T>(string texto) where T : IParsable<T> => T.Parse(texto, CultureInfo.InvariantCulture);
}

/// <summary>
/// Consultas armadas en TIEMPO DE EJECUCIÓN con árboles de expresión: el usuario elige la columna de orden y el texto a
/// buscar, y el ribosoma escribe el lambda que un programador habría escrito a mano. EF lo traduce igual que si lo fuera.
/// </summary>
internal static class ConsultaDinamica
{
    /// <summary>
    /// Expression.Constant(valor) pondría el valor LITERAL en el SQL (un plan nuevo por cada valor, y mala costumbre).
    /// Un campo de un objeto CAPTURADO es lo que produce un closure de C#, y EF lo convierte en @parámetro. La Caja imita ese closure.
    /// </summary>
    private sealed class Caja<T>(T valor)
    {
        public readonly T Valor = valor;
    }

    private static MemberExpression Parametro(object valor, Type tipo)
    {
        var caja = Activator.CreateInstance(typeof(Caja<>).MakeGenericType(tipo), valor)!;
        return Expression.Field(Expression.Constant(caja), nameof(Caja<object>.Valor));
    }

    private static readonly MethodInfo Contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
    private static readonly MethodInfo Compare = typeof(string).GetMethod(nameof(string.Compare), [typeof(string), typeof(string)])!;

    /// <summary>x => (x.A != null &amp;&amp; x.A.Contains(t)) || (x.B != null &amp;&amp; x.B.Contains(t)) || …  →  WHERE A LIKE … OR B LIKE …</summary>
    public static Expression<Func<T, bool>>? Buscar<T>(IEnumerable<IProperty> propiedades, string texto)
    {
        var x = Expression.Parameter(typeof(T), "x");
        var t = Parametro(texto, typeof(string));
        Expression? cuerpo = null;
        foreach (var p in propiedades.Where(p => p.ClrType == typeof(string) && p.PropertyInfo is not null))
        {
            var columna = Expression.Property(x, p.PropertyInfo!);
            Expression condicion = Expression.Call(columna, Contains, t);
            if (p.IsNullable) condicion = Expression.AndAlso(Expression.NotEqual(columna, Expression.Constant(null, typeof(string))), condicion);
            cuerpo = cuerpo is null ? condicion : Expression.OrElse(cuerpo, condicion);
        }
        return cuerpo is null ? null : Expression.Lambda<Func<T, bool>>(cuerpo, x);
    }

    /// <summary>
    /// El predicado KEYSET: «después del último visto» en el orden (columna, id).
    /// x => x.Col > v || (x.Col == v &amp;&amp; x.Id > id)   (con &lt; si el orden es descendente).
    /// string no tiene operador &gt; en C#: se usa string.Compare(a, b) &gt; 0, que EF traduce a a &gt; b.
    /// </summary>
    public static Expression<Func<T, bool>> DespuesDe<T>(IProperty orden, object valor, IProperty clave, int id, bool descendente)
    {
        var x = Expression.Parameter(typeof(T), "x");
        var columna = Expression.Property(x, orden.PropertyInfo!);
        var v = Parametro(valor, orden.ClrType);
        var pk = Expression.Property(x, clave.PropertyInfo!);
        var idParam = Parametro(id, typeof(int));

        Expression Pasa(Expression a, Expression b) => orden.ClrType == typeof(string)
            ? Comparar(Expression.Call(Compare, a, b), Expression.Constant(0), descendente)
            : Comparar(a, b, descendente);

        var cuerpo = Expression.OrElse(
            Pasa(columna, v),
            Expression.AndAlso(Expression.Equal(columna, v), Comparar(pk, idParam, descendente)));
        return Expression.Lambda<Func<T, bool>>(cuerpo, x);
    }

    private static BinaryExpression Comparar(Expression a, Expression b, bool descendente) =>
        descendente ? Expression.LessThan(a, b) : Expression.GreaterThan(a, b);

    /// <summary>
    /// OrderBy por una columna elegida en ejecución: se arma x => x.Col y se invoca Queryable.OrderBy&lt;T, TCol&gt;
    /// cerrando el genérico con MakeGenericMethod (TCol solo se conoce ahora, no al compilar).
    /// </summary>
    public static IOrderedQueryable<T> Ordenar<T>(IQueryable<T> fuente, IProperty orden, IProperty clave, bool descendente)
    {
        var porColumna = Llamar(fuente, orden, descendente ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy));
        return orden == clave ? porColumna : Llamar(porColumna, clave, descendente ? nameof(Queryable.ThenByDescending) : nameof(Queryable.ThenBy));
    }

    private static IOrderedQueryable<T> Llamar<T>(IQueryable<T> fuente, IProperty propiedad, string metodo)
    {
        var x = Expression.Parameter(typeof(T), "x");
        var selector = Expression.Lambda(Expression.Property(x, propiedad.PropertyInfo!), x);
        var generico = typeof(Queryable).GetMethods().Single(m => m.Name == metodo && m.GetParameters().Length == 2)
                                        .MakeGenericMethod(typeof(T), propiedad.ClrType);
        return (IOrderedQueryable<T>)generico.Invoke(null, [fuente, selector])!;
    }
}
