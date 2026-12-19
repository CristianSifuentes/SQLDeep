using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E12_RequerimientoNuevo(ServicioPedidos pedidos, IBusDeEventos bus, AnaliticaVentas analitica,
                                           ILectorGeografia geografia, ILectorCatalogo catalogo) : IEscena
{
    public int Numero => 12;
    public string Titulo => "Llega un requerimiento nuevo: ventas por \"estado\" en Chile y Ecuador";
    public string Idea => "Un buen diseño no evita cambiar código: hace que el cambio sea pequeño, predecible y sin reescribir reglas.";
    public string Analogia => "La célula se adapta sin mutar su ADN: expresa una proteína nueva (el dato) y otra célula gana un receptor (Analítica).";
    public (string, string) Entrevista => (
        "¿Cómo sabes si tu arquitectura aguanta un cambio de requerimiento?",
        "Por la forma del diff: si el cambio AGREGA piezas y solo ajusta por dónde viaja el dato nuevo, el diseño funciona. "
        + "Si obliga a reescribir reglas o a tocar módulos ajenos, hay acoplamiento. Y antes del código: glosario y definición del negocio.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var subdivisiones = await geografia.SubdivisionesAsync(ct);
        var paises = (await catalogo.PaisesAsync(ct)).ToDictionary(p => p.PaisId);
        var clientes = (await catalogo.ClientesAsync(ct)).ToDictionary(c => c.ClienteId);

        Ui.Paso("Descubrimiento · glosario: el cliente dijo \"estado\"");
        foreach (var grupo in subdivisiones.GroupBy(s => s.PaisId))
            Ui.Info($"{paises[grupo.Key].NombrePais,-8} → {grupo.First().Tipo}: {string.Join(", ", grupo.Select(s => $"{s.Nombre} ({s.CodigoIso})"))}");
        Ui.Nota("Ni Chile ni Ecuador tienen estados. En el código: Subdivision (ISO 3166-2).");
        Ui.Nota("\"Solo Ecuador y Chile\" es DATO, no un if: un país sin subdivisiones cargadas se reporta por país.");

        Ui.Paso("Dato histórico: Ciudad es texto libre → mapeo (país, ciudad) → subdivisión");
        var muestra = clientes.Values.Where(c => c.PaisId is 1 or 2 or 10)
            .GroupBy(c => c.PaisId).OrderBy(g => g.Key).SelectMany(g => g.Take(4)); // hasta 4 por país
        foreach (var c in muestra)
        {
            var s = await geografia.ResolverAsync(c.PaisId, c.Ciudad, ct);
            var destino = s is null ? "sin subdivisión → se reporta por país" : $"{s.CodigoIso} {s.Nombre}";
            Ui.Info($"{c.NombreCompleto,-20} {paises[c.PaisId].CodigoPais}  {c.Ciudad ?? "(sin ciudad)",-12} → {destino}");
        }
        Ui.Nota("En Musa \"Santiago\" existe en Chile y en Panamá: el mapeo usa (país, ciudad), nunca la ciudad sola.");
        Ui.Nota("Para los 200 pedidos históricos esto es una APROXIMACIÓN (ciudad actual del cliente), y así se marca.");

        Ui.Paso("Ventas nuevas: la subdivisión se guarda como foto al crear el pedido");
        SolicitudPedido[] solicitudes =
        [
            new(8, 5, 5, [(3, 1)]),                             // Luciana, Concepción (CL)
            new(42, 18, 38, [(24, 1)]),                         // Renata, Guayaquil (EC)
            new(33, 17, 37, [(15, 2)], SubdivisionEnvioId: 7),  // Santiago vive en Quito, pero envía un regalo a Manabí
            new(21, 4, 4, [(31, 2)]),                           // Antonio, Santiago (CL)
            new(16, 3, 3, [(22, 3)]),                           // Jimena, Mendoza (AR): Argentina no tiene subdivisiones cargadas
        ];

        Pedido? deLuciana = null;
        foreach (var solicitud in solicitudes)
        {
            var r = await pedidos.CrearAsync(solicitud, ct);
            if (!r.Exito) { Ui.Mal($"Cliente {solicitud.ClienteId}: {r.Error}"); continue; }

            var p = r.Valor!;
            deLuciana ??= p.ClienteId == 8 ? p : null;
            var envio = subdivisiones.FirstOrDefault(s => s.SubdivisionId == p.SubdivisionEnvioId);
            var origen = solicitud.SubdivisionEnvioId is null ? "ciudad del cliente" : "dirección de envío explícita";
            Ui.Ok($"Pedido #{p.PedidoId} · {clientes[p.ClienteId].NombreCompleto,-17} {Ui.Dinero(p.Total),10} · envío: {envio?.CodigoIso ?? "—"} ({origen})");
        }
        await bus.EsperarInactivoAsync(ct);

        Ui.Paso("Reporte de Analítica: una célula NUEVA que solo escucha PedidoCreado");
        foreach (var (ubicacion, n, total) in analitica.Resumen())
            Ui.Info($"{ubicacion,-52} {n,3} pedidos  {Ui.Dinero(total),12}");
        Ui.Nota("Si corriste escenas anteriores, sus pedidos también aparecen: Analítica escucha a todo el organismo.");

        if (deLuciana is not null)
        {
            Ui.Paso("La foto no se mueve: Luciana se muda de Concepción a Valparaíso");
            var mudada = clientes[8] with { Ciudad = "Valparaíso" };
            var hoy = await geografia.ResolverAsync(mudada.PaisId, mudada.Ciudad, ct);
            var guardada = subdivisiones.First(s => s.SubdivisionId == deLuciana.SubdivisionEnvioId);
            Ui.Info($"Ciudad actual de Luciana → {hoy!.CodigoIso} {hoy.Nombre}");
            Ui.Ok($"Pedido #{deLuciana.PedidoId} sigue en {guardada.CodigoIso} {guardada.Nombre}: la venta ocurrió allá");
        }

        Ui.Paso("¿Cuánto código costó este requerimiento?");
        Ui.Ok("Agregado:   Subdivision, ILectorGeografia, GeografiaEnMemoria, IAgrupadorGeografico (+2 piezas), AnaliticaVentas, esta escena");
        Ui.Info("Ajustado:   Cliente (+Ciudad), Pedido (+SubdivisionEnvioId), SolicitudPedido, ServicioPedidos (+1 dependencia),");
        Ui.Info("            PedidoCreado (+campo opcional), los dos catálogos, Program.cs (registros)");
        Ui.Ok("Sin tocar:  Descuentos, Envío, Notificador, Notificaciones, Inventario, Lealtad, BusEnMemoria y la lógica de las escenas 1–11");
        Ui.Nota("Ninguna regla de negocio se reescribió. Lo caro no fue el código: fue el glosario y el dato histórico.");
        Ui.Nota("Con MUSA_CONN la geografía sigue en memoria: la base Musa aún no tiene tabla Subdivisiones y el demo no escribe en ella.");
    }
}
