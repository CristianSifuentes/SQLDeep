using System.Text.Json;
using System.Text.Json.Nodes;

namespace Musa.Contratos;

/// <summary>
/// Escena 33 · DC25, el contrato EXPLÍCITO de las hormonas en el cable. Hasta aquí el contrato era el tipo de C#: lo que
/// System.Text.Json decidiera (Item1/Item2 en las tuplas, y TotalConMoneda, una propiedad calculada, viajando de regalo).
/// Ahora el formato se escribe a mano, campo por campo, y es una capa anticorrupción en los dos sentidos:
///   - Escribir: siempre v1, camelCase, nombres explícitos, nada calculado. Documentado en docs/asyncapi.yaml.
///   - Leer: lector TOLERANTE. Entiende v1 y v0 (lo que publicaba la escena 30, grabado en Contratos/), ignora campos que no
///     conoce (un v2 que solo agregue campos se lee sin cambiar nada) y deja en null lo opcional que falte.
/// Reglas de evolución: agregar campos opcionales está bien; renombrar, quitar o cambiar el significado de uno NO es una
/// versión nueva: es una hormona nueva, con otro nombre. La routing key sigue siendo el nombre del tipo, para no tocar las
/// colas ya creadas (renombrarla sería romper a los suscriptores en producción).
/// </summary>
public static class ContratoHormonas
{
    public const int Version = 1;

    public static string NombreDe(Type tipo) => tipo.Name switch
    {
        nameof(PedidoCreado) => "musa.pedido.creado",
        nameof(PedidoEnviado) => "musa.pedido.enviado",
        nameof(SubPedidoEnviado) => "musa.subpedido.enviado",
        _ => throw new ArgumentException($"{tipo.Name} no tiene contrato en el cable.", nameof(tipo)),
    };

    public static byte[] Escribir(IHormona hormona)
    {
        var o = new JsonObject { ["version"] = Version, ["eventoId"] = hormona.EventoId };
        if (hormona.OcurrioEn is { } cuando) o["ocurrioEn"] = cuando.UtcDateTime.ToString("O"); // escena 42: opcional, compatible
        switch (hormona)
        {
            case PedidoCreado e:
                o["pedidoId"] = e.PedidoId;
                o["clienteId"] = e.ClienteId;
                o["total"] = e.Total;
                o["moneda"] = e.Moneda ?? Dinero.MonedaBase; // en el cable la moneda siempre va: nadie tiene que adivinarla
                if (e.SubdivisionEnvioId is { } sub) o["subdivisionEnvioId"] = sub;
                break;
            case PedidoEnviado e:
                o["pedidoId"] = e.PedidoId;
                o["clienteId"] = e.ClienteId;
                o["lineas"] = Pares(e.Lineas, "productoId");
                if (e.Variantes is { } v) o["variantes"] = Pares(v, "varianteId");
                break;
            case SubPedidoEnviado e:
                o["pedidoId"] = e.PedidoId;
                o["clienteId"] = e.ClienteId;
                o["vendedorId"] = e.VendedorId;
                o["variantes"] = Pares(e.Variantes, "varianteId");
                break;
            default:
                throw new ArgumentException($"{hormona.GetType().Name} no tiene contrato en el cable.", nameof(hormona));
        }
        return JsonSerializer.SerializeToUtf8Bytes(o);
    }

    /// <summary>Un sobre ilegible o sin un campo obligatorio es JsonException: el receptor lo manda a muertos sin reintentar.</summary>
    public static object Leer(Type tipo, ReadOnlySpan<byte> cuerpo, string? messageId = null)
    {
        try
        {
            return LeerSinEnvolver(tipo, cuerpo, messageId);
        }
        catch (Exception ex) when (ex is not JsonException) // un tipo equivocado («pedidoId":"abc») también es un sobre ilegible
        {
            throw new JsonException($"Sobre ilegible para {tipo.Name}: {ex.Message}", ex);
        }
    }

    private static object LeerSinEnvolver(Type tipo, ReadOnlySpan<byte> cuerpo, string? messageId)
    {
        var p = new Campos(JsonNode.Parse(cuerpo) as JsonObject ?? throw new JsonException("El cuerpo no es un objeto JSON."));
        var eventoId = p.GuidOpcional("eventoId")
                       ?? (Guid.TryParse(messageId, out var g) ? g : throw new JsonException("Sin eventoId ni MessageId: no se puede saber si es un duplicado."));
        var ocurrioEn = p.FechaOpcional("ocurrioEn"); // un mensaje sin hora no la inventa: queda null
        return tipo.Name switch
        {
            nameof(PedidoCreado) => new PedidoCreado(p.Entero("pedidoId"), p.Entero("clienteId"), p.Decimal("total"),
                                                     p.EnteroOpcional("subdivisionEnvioId"), p.TextoOpcional("moneda")) { EventoId = eventoId, OcurrioEn = ocurrioEn },
            nameof(PedidoEnviado) => new PedidoEnviado(p.Entero("pedidoId"), p.Entero("clienteId"), p.Pares("lineas", "productoId")!,
                                                       p.Pares("variantes", "varianteId", opcional: true)) { EventoId = eventoId, OcurrioEn = ocurrioEn },
            nameof(SubPedidoEnviado) => new SubPedidoEnviado(p.Entero("pedidoId"), p.Entero("clienteId"), p.Entero("vendedorId"),
                                                             p.Pares("variantes", "varianteId")!) { EventoId = eventoId, OcurrioEn = ocurrioEn },
            _ => throw new JsonException($"No hay contrato para {tipo.Name}."),
        };
    }

    private static JsonArray Pares(IEnumerable<(int Id, int Cantidad)> pares, string nombreId) =>
        [.. pares.Select(x => new JsonObject { [nombreId] = x.Id, ["cantidad"] = x.Cantidad })];

    /// <summary>Busca cada campo sin distinguir mayúsculas (v0 era PascalCase, v1 es camelCase).</summary>
    private sealed class Campos(JsonObject raiz)
    {
        private JsonNode? Nodo(JsonObject o, string nombre) =>
            o.FirstOrDefault(kv => string.Equals(kv.Key, nombre, StringComparison.OrdinalIgnoreCase)).Value;

        private JsonNode Obligatorio(string nombre) => Nodo(raiz, nombre) ?? throw new JsonException($"Falta el campo obligatorio «{nombre}».");

        public int Entero(string n) => Obligatorio(n).GetValue<int>();
        public decimal Decimal(string n) => Obligatorio(n).GetValue<decimal>();
        public int? EnteroOpcional(string n) => Nodo(raiz, n)?.GetValue<int>();
        public string? TextoOpcional(string n) => Nodo(raiz, n)?.GetValue<string>();
        public Guid? GuidOpcional(string n) => Nodo(raiz, n) is { } v ? Guid.Parse(v.GetValue<string>()) : null;
        public DateTimeOffset? FechaOpcional(string n) =>
            Nodo(raiz, n) is { } v ? DateTimeOffset.Parse(v.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture) : null;

        /// <summary>v1: [{"productoId":22,"cantidad":2}] · v0: [{"Item1":22,"Item2":2}]. Los dos se leen igual.</summary>
        public IReadOnlyList<(int, int)>? Pares(string nombre, string nombreId, bool opcional = false)
        {
            var nodo = Nodo(raiz, nombre);
            if (nodo is null)
                return opcional ? null : throw new JsonException($"Falta el campo obligatorio «{nombre}».");
            return [.. nodo.AsArray().Select(x => x!.AsObject()).Select(o =>
                ((Nodo(o, nombreId) ?? Nodo(o, "Item1") ?? throw new JsonException($"Una línea de «{nombre}» no tiene {nombreId}.")).GetValue<int>(),
                 (Nodo(o, "cantidad") ?? Nodo(o, "Item2") ?? throw new JsonException($"Una línea de «{nombre}» no tiene cantidad.")).GetValue<int>()))];
        }
    }
}
