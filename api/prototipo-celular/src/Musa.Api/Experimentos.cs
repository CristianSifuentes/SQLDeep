using System.Collections.Frozen;

namespace Musa.Api;

/// <summary>Un ejercicio que ESCRIBE: no se corre en el Dynabook, se hace con un caso de uso de su célula.</summary>
public sealed record Experimento(int Numero, string Titulo, string Celula, string Metodo, string Ruta, string Concepto, string Cuerpo = "");

/// <summary>El mapa de los ejercicios 70–78, 89, 95 y 99 hacia las células que los resuelven.</summary>
internal static class Experimentos
{
    public static IReadOnlyList<Experimento> Todos { get; } =
    [
        new(70, "Transacción: registrar un pedido", "Ventas + Catálogo", "POST", "/api/pedidos",
            "Saga de dos pasos: Catálogo reserva (atómico) y Ventas guarda en UN SaveChanges; si falla, compensa liberando el stock.",
            """{ "clienteId": 7, "sucursalId": 8, "empleadoId": 8, "lineas": [ { "productoId": 21, "cantidad": 2 }, { "productoId": 23, "cantidad": 3 } ] }"""),
        new(71, "TRY…CATCH", "Organismo (sistema inmune)", "POST", "/api/pedidos",
            "El error 547 (CHECK/FK) no llega como 500: SistemaInmune lo reconoce y responde 400/409 con ProblemDetails.",
            """{ "clienteId": 99999, "sucursalId": 8, "empleadoId": 8, "lineas": [ { "productoId": 21, "cantidad": 1 } ] }"""),
        new(72, "Procedimiento transaccional robusto", "Catálogo", "POST", "/api/pedidos",
            "UPDATE … WHERE Stock >= @n verifica y descuenta en un paso; si no alcanza, 409 y ROLLBACK de las líneas previas.",
            """{ "clienteId": 7, "sucursalId": 8, "empleadoId": 8, "lineas": [ { "productoId": 14, "cantidad": 999 } ] }"""),
        new(73, "Trigger: descontar stock", "Catálogo", "POST", "/api/catalogo/obras/{id}/reservar",
            "Sin trigger: el descuento es parte explícita del caso de uso (la reserva). Si llega a 0, la hormona StockAgotado avisa.", """{ "cantidad": 3 }"""),
        new(74, "Auditoría de precios", "Catálogo → Notificaciones", "PUT", "/api/catalogo/obras/{id}/precio",
            "Sin trigger: Obra registra PrecioCambiado, Catálogo libera PrecioActualizado y Notificaciones lo anota (GET /api/notificaciones/auditoria-precios).",
            """{ "precio": 26.24 }"""),
        new(75, "UPDATE con OUTPUT", "Catálogo", "POST", "/api/catalogo/categorias/{id}/subir-precios",
            "UPDATE … OUTPUT deleted.Precio, inserted.Precio con SqlQuery parametrizado (ExecuteUpdate solo devuelve el conteo).",
            """{ "porcentaje": 10, "simular": true }"""),
        new(76, "MERGE desde staging", "Catálogo", "POST", "/api/catalogo/importar?simular=true",
            "El CSV es la tabla de staging; LectorCsv (ref struct sobre ReadOnlySpan<char>) lo lee sin copiar; INSERT/UPDATE en un SaveChanges.",
            "CodigoProducto,NombreProducto,CategoriaID,Precio,Stock\nPINT-002,Acuarela Puerto de Valparaíso,1,359.99,50\nLIB-005,Guayasamín - Obra Esencial,6,19.99,120\nILUS-005,Lámina Colibríes de Colombia,8,29.99,80"),
        new(77, "Recalcular totales", "Ventas", "POST", "/api/ventas/mantenimiento/recalcular-totales?simular=true",
            "Detecta Total <> SUM(detalle) y corrige con UN ExecuteUpdate con subconsulta (no un bucle)."),
        new(78, "Borrado seguro de cancelados", "Ventas", "POST", "/api/ventas/mantenimiento/purgar-cancelados?simular=true",
            "ExecuteDelete de los hijos y luego del padre, en una transacción; simular = ROLLBACK."),
        new(89, "Calidad de datos: la regla para el futuro", "Organismo (sistema inmune)", "GET", "/api/consultas/ejercicios/89",
            "El diagnóstico es una lectura (89). La FK compuesta (EmpleadoID, SucursalID) es una decisión de esquema: no se aplica sola desde la API."),
        new(95, "Reserva de stock sin sobreventa", "Catálogo", "POST", "/api/organismo/experimentos/concurrencia?productoId=14&compradores=20",
            "20 compradores a la vez por la última unidad: Task.WhenAll + scopes aislados. Nunca se vende más de lo que hay."),
        new(99, "Tabla temporal versionada", "Notificaciones", "GET", "/api/notificaciones/auditoria-precios",
            "La base no tiene SYSTEM_VERSIONING (crearla es un cambio de esquema). El historial de precios del organismo es la bitácora de hormonas."),
    ];

    private static readonly FrozenDictionary<int, Experimento> PorNumero = Todos.ToFrozenDictionary(e => e.Numero);

    public static Experimento? Buscar(int numero) => PorNumero.GetValueOrDefault(numero);
}
