using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Musa.Messaging;
using Musa.Persistencia;
using Musa.SharedKernel;

namespace Musa.Ribosoma;

/// <summary>
/// El RIBOSOMA: una sola implementación genérica que sintetiza el CRUD de cualquier tabla.
///
/// Biología: el ribosoma no sabe qué proteína va a fabricar; lee el ARN mensajero y la arma aminoácido por aminoácido.
/// Aquí, MapRibosoma&lt;TContexto, TEntidad&gt; no sabe qué tabla es: lee el modelo de EF (el ARN) y arma los 6 endpoints.
/// Por eso Paises, Sucursales, Empleados, TiposCliente, Clientes y Categorias no tienen ni una línea de CRUD propia.
///
/// Es para las tablas SIN reglas de negocio ricas (procariotas). Productos y Pedidos tienen ADN propio (Catálogo y Ventas):
/// el ribosoma solo los LEE; sus cambios pasan por los casos de uso del dominio.
/// </summary>
public static class RibosomaExtensions
{
    public static RouteGroupBuilder MapRibosoma<TContexto, TEntidad>(this IEndpointRouteBuilder app, string celula, string recurso,
                                                                    Capacidades capacidades = Capacidades.Todas)
        where TContexto : DbContext
        where TEntidad : class
    {
        var ruta = $"/api/{Minusculas(celula)}/{recurso}";
        var grupo = app.MapGroup(ruta).WithTags($"Célula {celula}");
        var nombre = $"{celula}.{recurso}";

        grupo.MapGet("/_esquema", (TContexto db) =>
            {
                var arn = ArnMensajero<TEntidad>.Leer(db);
                return new Esquema(celula, recurso, ruta, ArnMensajero<TEntidad>.JsonNombre(arn.Clave.Name), capacidades, arn.Campos);
            })
            .WithSummary($"El esquema de {recurso}: columnas, tipos, obligatorios y largos (sale del modelo de EF)")
            .WithName($"{nombre}.esquema");

        if (capacidades.HasFlag(Capacidades.Lectura))
        {
            grupo.MapGet("/", ListarAsync<TContexto, TEntidad>)
                 .WithSummary($"Lista {recurso}: ?buscar=texto · ?orden=campo o -campo · ?tamano=20 · ?cursor=… (keyset)")
                 .WithName($"{nombre}.listar");
            grupo.MapGet("/{id:int}", ObtenerAsync<TContexto, TEntidad>)
                 .WithSummary($"Una fila de {recurso} por su clave")
                 .WithName($"{nombre}.obtener");
        }
        if (capacidades.HasFlag(Capacidades.Alta))
            grupo.MapPost("/", (JsonElement cuerpo, TContexto db, IBusEventos bus, IOptions<JsonOptions> json, CancellationToken ct) =>
                    AltaAsync<TContexto, TEntidad>(cuerpo, db, bus, json, celula, recurso, ruta, ct))
                 .WithSummary($"Crea una fila en {recurso} (valida con el modelo, IValidable y las restricciones de la base)")
                 .WithName($"{nombre}.alta");
        if (capacidades.HasFlag(Capacidades.Cambio))
            grupo.MapPut("/{id:int}", (int id, JsonElement cuerpo, TContexto db, IBusEventos bus, IOptions<JsonOptions> json, CancellationToken ct) =>
                    CambioAsync<TContexto, TEntidad>(id, cuerpo, db, bus, json, celula, recurso, ct))
                 .WithSummary($"Reemplaza una fila de {recurso}")
                 .WithName($"{nombre}.cambio");
        if (capacidades.HasFlag(Capacidades.Baja))
            grupo.MapDelete("/{id:int}", (int id, TContexto db, IBusEventos bus, CancellationToken ct) =>
                    BajaAsync<TContexto, TEntidad>(id, db, bus, celula, recurso, ct))
                 .WithSummary($"Borra una fila de {recurso} (409 si otras filas la usan)")
                 .WithName($"{nombre}.baja");
        return grupo;
    }

    private static string Minusculas(string texto) => texto.ToLowerInvariant()
        .Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u');

    // ── LEER ──────────────────────────────────────────────────────────────────────────────────────────────────────────
    private static async Task<IResult> ListarAsync<TContexto, TEntidad>(TContexto db, string? buscar, string? orden, int? tamano, string? cursor, CancellationToken ct)
        where TContexto : DbContext where TEntidad : class
    {
        var arn = ArnMensajero<TEntidad>.Leer(db);
        IQueryable<TEntidad> filas = db.Set<TEntidad>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar) && ConsultaDinamica.Buscar<TEntidad>(arn.Propiedades, buscar.Trim()) is { } filtro)
            filas = filas.Where(filtro);
        var total = await filas.CountAsync(ct);

        // orden = "precio" (ascendente) o "-precio" (descendente). Por defecto, la clave.
        var descendente = orden?.StartsWith('-') == true;
        var columna = string.IsNullOrWhiteSpace(orden) ? arn.Clave : arn.Buscar(orden.TrimStart('-'));
        if (columna is null || !arn.Campos.Single(c => c.Nombre == ArnMensajero<TEntidad>.JsonNombre(columna.Name)).Ordenable)
            return Results.Problem(statusCode: 400, title: "Ribosoma.OrdenInvalido",
                                   detail: $"No se puede ordenar por «{orden}». Mira /_esquema: solo las columnas con ordenable = true.");

        if (cursor is not null)
        {
            if (!Cursor.TryDecodificar(cursor, out var valorTexto, out var ultimoId))
                return Results.Problem(statusCode: 400, title: "Ribosoma.CursorInvalido", detail: "El cursor no es válido: úsalo tal como llegó en «siguiente».");
            var valor = ArnMensajero<TEntidad>.DesdeTexto(valorTexto, columna.ClrType);
            filas = filas.Where(ConsultaDinamica.DespuesDe<TEntidad>(columna, valor, arn.Clave, ultimoId, descendente));
        }

        var n = Math.Clamp(tamano ?? 20, 1, 100);
        // Se pide UNA fila de más: si llega, hay página siguiente (sin un segundo COUNT).
        var pagina = await ConsultaDinamica.Ordenar(filas, columna, arn.Clave, descendente).Take(n + 1).ToListAsync(ct);
        string? siguiente = null;
        if (pagina.Count > n)
        {
            pagina.RemoveAt(n);
            var ultima = pagina[^1];
            siguiente = Cursor.Codificar(ArnMensajero<TEntidad>.ATexto(columna.GetGetter().GetClrValue(ultima)!),
                                         (int)arn.Clave.GetGetter().GetClrValue(ultima)!);
        }
        return Results.Ok(new PaginaRibosoma([.. pagina.Select(arn.Fila)], total, siguiente));
    }

    private static async Task<IResult> ObtenerAsync<TContexto, TEntidad>(int id, TContexto db, CancellationToken ct)
        where TContexto : DbContext where TEntidad : class
    {
        var arn = ArnMensajero<TEntidad>.Leer(db);
        return await db.Set<TEntidad>().FindAsync([id], ct) is { } entidad
            ? Results.Ok(arn.Fila(entidad))
            : NoExiste(typeof(TEntidad).Name, id);
    }

    // ── ESCRIBIR ──────────────────────────────────────────────────────────────────────────────────────────────────────
    private static async Task<IResult> AltaAsync<TContexto, TEntidad>(JsonElement cuerpo, TContexto db, IBusEventos bus, IOptions<JsonOptions> json,
                                                                     string celula, string recurso, string ruta, CancellationToken ct)
        where TContexto : DbContext where TEntidad : class
    {
        var arn = ArnMensajero<TEntidad>.Leer(db);
        if (Leer<TEntidad>(cuerpo, json.Value.SerializerOptions) is not { } nueva) return CuerpoInvalido();
        arn.Clave.PropertyInfo!.SetValue(nueva, 0);                       // la clave la pone la base (IDENTITY)
        if (Validar(arn, nueva) is { } problema) return problema;

        db.Add(nueva);
        if (await GuardarAsync(db, ct) is { } error) return error;
        var id = (int)arn.Clave.GetGetter().GetClrValue(nueva)!;          // EF la leyó del OUTPUT INSERTED del mismo INSERT
        await bus.PublicarAsync(new CelulaModificada(celula, recurso, "alta", id), ct);
        return Results.Created($"{ruta}/{id}", arn.Fila(nueva));
    }

    private static async Task<IResult> CambioAsync<TContexto, TEntidad>(int id, JsonElement cuerpo, TContexto db, IBusEventos bus, IOptions<JsonOptions> json,
                                                                       string celula, string recurso, CancellationToken ct)
        where TContexto : DbContext where TEntidad : class
    {
        var arn = ArnMensajero<TEntidad>.Leer(db);
        if (await db.Set<TEntidad>().FindAsync([id], ct) is not { } actual) return NoExiste(typeof(TEntidad).Name, id);
        if (Leer<TEntidad>(cuerpo, json.Value.SerializerOptions) is not { } cambios) return CuerpoInvalido();
        arn.Clave.PropertyInfo!.SetValue(cambios, id);                    // la clave sale de la URL, no del cuerpo

        // SetValues copia propiedad por propiedad y el change tracker marca SOLO las que cambiaron: el UPDATE lleva
        // únicamente esas columnas (menos log, y un trigger como el del ejercicio 74 ve exactamente qué cambió).
        db.Entry(actual).CurrentValues.SetValues(cambios);
        if (Validar(arn, actual) is { } problema) return problema;
        if (await GuardarAsync(db, ct) is { } error) return error;
        await bus.PublicarAsync(new CelulaModificada(celula, recurso, "cambio", id), ct);
        return Results.Ok(arn.Fila(actual));
    }

    private static async Task<IResult> BajaAsync<TContexto, TEntidad>(int id, TContexto db, IBusEventos bus, string celula, string recurso, CancellationToken ct)
        where TContexto : DbContext where TEntidad : class
    {
        var arn = ArnMensajero<TEntidad>.Leer(db);
        try
        {
            // ExecuteDelete: un DELETE … WHERE directo, sin cargar la fila antes (EF 7+). Devuelve las filas afectadas.
            var borradas = await db.Set<TEntidad>()
                                   .Where(e => EF.Property<int>(e, arn.Clave.Name) == id)
                                   .ExecuteDeleteAsync(ct);
            if (borradas == 0) return NoExiste(typeof(TEntidad).Name, id);
        }
        catch (Exception ex) when (SistemaInmune.Reconocer(ex) is { } error)   // filtro de excepción: solo atrapa lo que reconoce
        {
            return Problema(error);
        }
        await bus.PublicarAsync(new CelulaModificada(celula, recurso, "baja", id), ct);
        return Results.NoContent();
    }

    // ── Piezas ───────────────────────────────────────────────────────────────────────────────────────────────────────
    private static TEntidad? Leer<TEntidad>(JsonElement cuerpo, JsonSerializerOptions opciones)
    {
        try { return cuerpo.Deserialize<TEntidad>(opciones); }
        catch (JsonException) { return default; }
    }

    /// <summary>Las reglas que el MODELO ya conoce (obligatorio, largo) más las propias de la entidad (IValidable).</summary>
    private static IResult? Validar<TEntidad>(ArnMensajero<TEntidad> arn, TEntidad entidad) where TEntidad : class
    {
        var errores = new Dictionary<string, List<string>>();
        void Agregar(string campo, string mensaje) => (errores.TryGetValue(campo, out var l) ? l : errores[campo] = []).Add(mensaje);

        foreach (var p in arn.Propiedades.Where(p => !p.IsPrimaryKey()))
        {
            var valor = p.GetGetter().GetClrValue(entidad);
            var campo = ArnMensajero<TEntidad>.JsonNombre(p.Name);
            if (!p.IsNullable && valor is null or "") Agregar(campo, "Es obligatorio.");
            if (valor is string s && p.GetMaxLength() is int max && s.Length > max) Agregar(campo, $"Admite hasta {max} caracteres.");
        }
        if (entidad is IValidable validable)
            foreach (var (campo, mensaje) in validable.Validar()) Agregar(ArnMensajero<TEntidad>.JsonNombre(campo), mensaje);

        return errores.Count == 0 ? null : Results.ValidationProblem(errores.ToDictionary(e => e.Key, e => e.Value.ToArray()));
    }

    private static async Task<IResult?> GuardarAsync(DbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateException ex) when (SistemaInmune.Reconocer(ex) is { } error)
        {
            return Problema(error);
        }
    }

    private static IResult Problema(Error error) => Results.Problem(
        statusCode: error.Tipo switch { TipoError.Validacion => 400, TipoError.NoEncontrado => 404, _ => 409 },
        title: error.Codigo, detail: error.Descripcion);

    private static IResult NoExiste(string tipo, int id) =>
        Results.Problem(statusCode: 404, title: $"{tipo}.NoExiste", detail: $"No existe {tipo} con clave {id}.");

    private static IResult CuerpoInvalido() =>
        Results.Problem(statusCode: 400, title: "Ribosoma.CuerpoInvalido", detail: "El cuerpo no es un JSON válido para este recurso.");
}
