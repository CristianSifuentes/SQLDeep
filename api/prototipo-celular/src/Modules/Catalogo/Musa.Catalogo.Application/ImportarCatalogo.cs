using System.Globalization;
using Musa.Catalogo.Domain;
using Musa.Messaging;
using Musa.SharedKernel;

namespace Musa.Catalogo.Application;

/// <summary>
/// Un lector de CSV que NO copia el texto: recorre un ReadOnlySpan&lt;char&gt; (una «ventana» sobre el string original)
/// y corta líneas y campos moviendo la ventana. Solo se crea un string por campo, al final, cuando ya se sabe qué es.
///
/// Es un REF STRUCT porque guarda un Span: vive solo en la pila. No puede ser campo de una clase, ni capturarse en una
/// lambda, ni cruzar un await (el estado de un método async vive en el heap). Por eso el import PRIMERO lee todo el CSV
/// de forma sincrónica y DESPUÉS hace el trabajo asíncrono con la base.
/// </summary>
public ref struct LectorCsv(ReadOnlySpan<char> texto, char separador = ',')
{
    private ReadOnlySpan<char> _resto = texto;

    public int Linea { get; private set; }

    /// <summary>Lee la siguiente línea no vacía. Soporta campos entre comillas con separadores y comillas dobles ("").</summary>
    public bool LeerFila(List<string> campos)
    {
        campos.Clear();
        while (!_resto.IsEmpty)
        {
            var fin = _resto.IndexOf('\n');
            var linea = fin < 0 ? _resto : _resto[..fin];
            _resto = fin < 0 ? [] : _resto[(fin + 1)..];
            Linea++;
            linea = linea.TrimEnd('\r');
            if (linea.IsWhiteSpace()) continue;
            Partir(linea, campos, separador);
            return true;
        }
        return false;
    }

    private static void Partir(ReadOnlySpan<char> linea, List<string> campos, char separador)
    {
        while (true)
        {
            if (linea.Length > 0 && linea[0] == '"')
            {
                // Campo entre comillas: termina en una comilla que NO va seguida de otra comilla.
                var i = 1;
                while (i < linea.Length && !(linea[i] == '"' && (i + 1 == linea.Length || linea[i + 1] != '"'))) i += linea[i] == '"' ? 2 : 1;
                campos.Add(linea[1..Math.Min(i, linea.Length)].ToString().Replace("\"\"", "\""));
                linea = i + 1 < linea.Length ? linea[(i + 1)..] : [];
                if (linea.IsEmpty) return;
                linea = linea[1..];                                       // salta el separador
                continue;
            }
            var coma = linea.IndexOf(separador);
            if (coma < 0)
            {
                campos.Add(linea.Trim().ToString());
                return;
            }
            campos.Add(linea[..coma].Trim().ToString());
            linea = linea[(coma + 1)..];
        }
    }
}

public sealed record FilaCsv(int Linea, string Codigo, string Nombre, int CategoriaId, decimal Precio, int Stock);
public sealed record FilaImportada(int Linea, string Codigo, string Accion, decimal? PrecioAntes, decimal? PrecioDespues, int? StockAntes, int? StockDespues, string? Mensaje = null);

/// <summary>
/// Ejercicio 76 (MERGE desde staging) como caso de uso: el CSV es la tabla de staging. Para cada código:
/// existe y cambió → UPDATE; existe igual → sin cambios; no existe → INSERT. Con «simular» se calcula el MERGE sin aplicarlo
/// (lo que en SQL sería BEGIN TRAN … ROLLBACK). Todo se guarda en UN SaveChanges: una transacción, todo o nada.
/// </summary>
public sealed class ImportarCatalogoHandler(IObraRepository obras, IBusEventos bus)
{
    public static Result<IReadOnlyList<FilaCsv>> Leer(string csv)
    {
        var filas = new List<FilaCsv>();
        var campos = new List<string>(5);
        var lector = new LectorCsv(csv);
        if (!lector.LeerFila(campos) || !campos.SequenceEqual(["CodigoProducto", "NombreProducto", "CategoriaID", "Precio", "Stock"], StringComparer.OrdinalIgnoreCase))
            return Error.Validacion("Csv.Encabezado", "La primera línea debe ser: CodigoProducto,NombreProducto,CategoriaID,Precio,Stock");
        while (lector.LeerFila(campos))
        {
            if (campos.Count != 5
                || !int.TryParse(campos[2], CultureInfo.InvariantCulture, out var categoria)
                || !decimal.TryParse(campos[3], NumberStyles.Number, CultureInfo.InvariantCulture, out var precio)
                || !int.TryParse(campos[4], CultureInfo.InvariantCulture, out var stock))
                return Error.Validacion("Csv.Fila", $"La línea {lector.Linea} no tiene el formato esperado: «{string.Join(",", campos)}».");
            filas.Add(new FilaCsv(lector.Linea, campos[0].ToUpperInvariant(), campos[1], categoria, precio, stock));
        }
        if (filas.GroupBy(f => f.Codigo).FirstOrDefault(g => g.Count() > 1) is { } repetido)
            return Error.Validacion("Csv.CodigoRepetido", $"El código {repetido.Key} aparece {repetido.Count()} veces (la tabla de staging tiene PRIMARY KEY).");
        return Result<IReadOnlyList<FilaCsv>>.De(filas);
    }

    public async Task<Result<IReadOnlyList<FilaImportada>>> ManejarAsync(string csv, bool simular, CancellationToken ct)
    {
        var leidas = Leer(csv);                                    // sincrónico: el ref struct no cruza el await
        if (!leidas.EsExito) return leidas.Error!;
        var existentes = (await obras.PorCodigosAsync([.. leidas.Valor.Select(f => f.Codigo)], ct)).ToDictionary(o => o.Codigo);

        var resultado = new List<FilaImportada>();
        var tocadas = new List<Obra>();
        foreach (var f in leidas.Valor)
        {
            if (existentes.TryGetValue(f.Codigo, out var obra))
            {
                var (precioAntes, stockAntes) = (obra.Precio.Valor, obra.Stock);
                if (precioAntes == f.Precio && stockAntes == f.Stock)
                {
                    resultado.Add(new FilaImportada(f.Linea, f.Codigo, "SIN CAMBIOS", precioAntes, f.Precio, stockAntes, f.Stock));
                    continue;
                }
                if (!simular)
                {
                    var r = obra.CambiarPrecio(f.Precio);
                    if (!r.EsExito) return r.Error!;
                    var diferencia = f.Stock - obra.Stock;
                    if (diferencia > 0) obra.Reponer(diferencia);
                    else if (diferencia < 0) obra.Reservar(-diferencia);
                    tocadas.Add(obra);
                }
                resultado.Add(new FilaImportada(f.Linea, f.Codigo, "UPDATE", precioAntes, f.Precio, stockAntes, f.Stock));
            }
            else
            {
                var nueva = Obra.Crear(f.Codigo, f.Nombre, f.CategoriaId, f.Precio, f.Stock);
                if (!nueva.EsExito) return Error.Validacion(nueva.Error!.Codigo, $"Línea {f.Linea}: {nueva.Error.Descripcion}");
                if (!simular) obras.Agregar(nueva.Valor);
                resultado.Add(new FilaImportada(f.Linea, f.Codigo, "INSERT", null, f.Precio, null, f.Stock));
            }
        }
        if (!simular)
        {
            await obras.GuardarAsync(ct);
            foreach (var obra in tocadas) await Hormonas.LiberarAsync(bus, obra, ct);
        }
        return Result<IReadOnlyList<FilaImportada>>.De(resultado);
    }
}
