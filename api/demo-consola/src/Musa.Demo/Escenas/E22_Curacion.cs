using Musa.Demo.Aplicacion;
using Musa.Demo.Curacion;
using Musa.Demo.Datos;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E22_Curacion(ServicioPedidos pedidos, IBusDeEventos bus, Tendencias tendencias,
                                 IRepositorioPedidos repositorio, ILectorCatalogo catalogo) : IEscena
{
    public int Numero => 22;
    public string Titulo => "Curación como proyección: lo que se recomienda nunca se escribe en el producto";
    public string Idea => "«Más vendidos», «tendencias» y «galería de la semana» son vistas que se calculan escuchando hechos. Se pueden tirar y reconstruir.";
    public string Analogia => "Detección de quórum: muchas señales pequeñas, sumadas, cambian lo que ve toda la colonia. Ninguna bacteria lleva escrito «soy tendencia».";
    public (string, string) Entrevista => (
        "¿Dónde guardas «más vendidos»? ¿Una columna en Productos?",
        "No. Es una proyección: un receptor que escucha PedidoEnviado y mantiene su propia vista, fuera del sistema "
        + "operacional. Como no es la fuente de verdad, la puedo tirar y reconstruir desde los pedidos. Las colecciones curadas "
        + "guardan solo IDs y fechas, y lo patrocinado se etiqueta: nunca se mezcla en silencio con lo editorial.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("La regla: la curación solo LEE");
        Ui.Info("✗ Productos.EsBestseller, Productos.EsRecomendado, Productos.Orden: cada idea de marketing, una migración y un UPDATE masivo");
        Ui.Info("✓ Un receptor de PedidoEnviado que mantiene su propia vista; colecciones que guardan IDs y fechas");

        Ui.Paso("Más vendidos, en vivo, desde el bus");
        var porId = (await catalogo.ProductosAsync(ct)).ToDictionary(p => p.ProductoId);
        foreach (var solicitud in new SolicitudPedido[] { new(8, 4, 4, [(22, 3), (36, 1)]), new(6, null, null, [(22, 2), (2, 1)]), new(94, 1, 1, [(36, 2)]) })
        {
            var r = await pedidos.CrearAsync(solicitud, ct);
            if (r.Exito) await pedidos.EnviarAsync(r.Valor!.PedidoId, ct);
        }
        await bus.EsperarInactivoAsync(ct);
        var enVivo = tendencias.MasVendidos(5);
        foreach (var (productoId, unidades) in enVivo)
            Ui.Ok($"{unidades,3} u.  #{productoId,-3} {porId.GetValueOrDefault(productoId)?.NombreProducto ?? "(ya no está en el catálogo)"}");
        Ui.Nota("Si corriste las escenas anteriores, sus envíos también cuentan: Curación escucha a todo el organismo.");

        Ui.Paso("Tirar la proyección y reconstruirla desde la fuente de verdad");
        var reconstruida = Tendencias.Reconstruir(repositorio.Todos()).MasVendidos(5);
        Ui.Info($"Reconstruida desde los {repositorio.Todos().Count} pedidos guardados: {string.Join(" · ", reconstruida.Select(t => $"#{t.ProductoId}={t.Unidades}"))}");
        if (reconstruida.SequenceEqual(enVivo)) Ui.Ok("Coincide con la vista en vivo: la proyección es desechable");
        else Ui.Mal("No coincide: algún envío no quedó en los pedidos guardados (eso es justo lo que una bandeja de salida evitaría)");

        Ui.Paso("Colecciones curadas, con fechas (EJEMPLOS, no datos de Musa)");
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        Coleccion[] colecciones =
        [
            new(1, "Paisajes de los Andes", "Equipo Musa", new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), new(2027, 1, 15, 0, 0, 0, TimeSpan.Zero), [1, 15, 2, 999]),
            new(2, "Exposición de invierno", "Equipo Musa", new(2027, 6, 21, 0, 0, 0, TimeSpan.Zero), new(2027, 8, 31, 0, 0, 0, TimeSpan.Zero), [33, 36]),
            new(3, "Galería de la semana: Cerro Alegre", "Galería Cerro Alegre", new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero), new(2026, 12, 22, 0, 0, 0, TimeSpan.Zero), [33], Patrocinada: true),
        ];
        var catalogoActual = await catalogo.ProductosAsync(ct);
        foreach (var c in colecciones)
        {
            var visibles = c.Visibles(catalogoActual);
            var texto = $"{c.Etiqueta,-48} {visibles.Count} obras visibles de {c.ProductoIds.Count}";
            if (c.VigenteEn(reloj.GetUtcNow())) Ui.Ok(texto); else Ui.Info($"{texto} · no vigente hoy");
        }
        Ui.Nota("«Paisajes» pide el producto #999, que no existe: lo omite sin romperse. El catálogo nunca supo que fue curado.");
        Ui.Nota("La galería pagó su lugar (un Boost): se etiqueta PATROCINADA y no se mezcla con «más vendidos».");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   módulo Curacion/ (Tendencias, Coleccion), una suscripción al bus, esta escena");
        Ui.Ok("Sin tocar:  Producto, Pedido, ServicioPedidos, los demás receptores y las escenas 1–21 (Curación no escribe en consola)");
        Ui.Info("Vigilado:   CuracionTests revisa que el módulo Curacion/ no dependa de nada que escriba (servicios, repositorios, publicar)");

        Ui.Paso("En la base");
        Ui.Info("La proyección vive en su propia tabla (o vista materializada) y se recalcula por lotes: nunca consulta en vivo las tablas de pedidos (Plan FDE: nada de cargas analíticas sobre sistemas operacionales)");
    }
}
