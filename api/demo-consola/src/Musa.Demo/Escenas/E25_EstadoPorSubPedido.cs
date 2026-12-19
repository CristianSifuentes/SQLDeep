using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Liquidaciones;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E25_EstadoPorSubPedido(ILectorCatalogo catalogo, ILectorVariantes variantes, CalculadoraDescuentos descuentos,
                                           ILectorGeografia geografia) : IEscena
{
    public int Numero => 25;
    public string Titulo => "Estado por sub-pedido: cada vendedor despacha lo suyo (R17)";
    public string Idea => "En una plataforma un pedido sale en varios paquetes. El estado baja al sub-pedido y el del pedido pasa a ser la suma: «Enviado» sigue significando «salió todo».";
    public string Analogia => "Un organismo multicelular: cada órgano tiene su ritmo, pero «el organismo duerme» solo cuando todos lo hacen. Nadie redefine qué es dormir.";
    public (string, string) Entrevista => (
        "Tu marketplace tiene pedidos con productos de varios vendedores. ¿Dónde vive el estado de envío?",
        "En el sub-pedido de cada vendedor. El estado del pedido se deriva: pasa a Enviado cuando salió la última parte, así que quien "
        + "ya escuchaba ese evento no cambia. Para lo parcial publico un evento NUEVO (SubPedidoEnviado) en vez de cambiar el significado "
        + "del viejo. Y lo que destraba: al vendedor se le liquida cuando sale su parte, no cuando sale la de los demás.");

    // EJEMPLOS: la galería y la xilografía enmarcada de la escena 17; el bloc es de Musa.
    private static readonly Vendedor Galeria = new(VendedoresEnMemoria.GaleriaDeEjemplo, "Galería Cerro Alegre (ejemplo)", 2, 0.20m);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
        new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: VendedoresEnMemoria.GaleriaDeEjemplo);

    public async Task EjecutarAsync(CancellationToken ct)
    {
        // Un bus y un repositorio propios de la escena: las hormonas de aquí no mueven el inventario de las demás.
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var repo = new PedidosEnMemoria();
        var servicio = new ServicioPedidos(catalogo, variantes, repo, descuentos, bus, geografia, TimeProvider.System);
        bus.Suscribir<SubPedidoEnviado>("Seguimiento", (e, _) =>
        {
            Ui.Hormona($"Seguimiento ← SubPedidoEnviado #{e.PedidoId}: salió la parte del vendedor #{e.VendedorId} ({e.Variantes.Count} línea)");
            return Task.CompletedTask;
        });
        bus.Suscribir<PedidoEnviado>("Receptor de siempre", (e, _) =>
        {
            Ui.Hormona($"Receptor de siempre ← PedidoEnviado #{e.PedidoId}: {e.Lineas.Count} líneas, una sola vez");
            return Task.CompletedTask;
        });

        Ui.Paso("Auditoría · el estado es del pedido entero");
        Ui.Info("Código:  Pedido.Estado (EnProceso → Enviado → Completado) · Liquidacion.Proponer exige el pedido Enviado");
        Ui.Info("Base:    Pedidos.Estado, una columna por pedido");
        Ui.Nota("Si la galería despacha el lunes y Musa el viernes, hoy la galería no cobra hasta el viernes: R17.");

        Ui.Paso("Caso más simple: un solo vendedor");
        var deSiempre = Pedido.EnLinea(925, 8, DateTime.Now);
        deSiempre.AgregarLinea((await variantes.VariantesAsync(ct)).First(v => v.VarianteId == 22), 1);
        deSiempre.EnviarSubPedido(Vendedor.MusaId);
        Ui.Ok($"Enviar la parte de Musa → el pedido #{deSiempre.PedidoId} queda {deSiempre.Estado}: lo mismo que Enviar()");

        Ui.Paso("Un pedido mixto: el bloc de Musa y la xilografía de la galería");
        var mixto = Pedido.EnLinea(926, 8, DateTime.Now);
        mixto.AgregarLinea((await variantes.VariantesAsync(ct)).First(v => v.VarianteId == 22), 2);
        mixto.AgregarLinea(Enmarcada, 1);
        await repo.GuardarAsync(mixto, ct: ct);
        Mostrar(mixto);

        Ui.Paso("Lunes · la galería despacha su parte");
        await servicio.EnviarSubPedidoAsync(926, Galeria.VendedorId, ct);
        await bus.EsperarInactivoAsync(ct);
        Mostrar(mixto);
        Ui.Mal($"AgregarLinea(bloc)  → {mixto.AgregarLinea((await variantes.VariantesAsync(ct)).First(v => v.VarianteId == 22), 1).Error}");
        Ui.Mal($"Cancelar()          → {mixto.Cancelar().Error}");
        var liquidacion = Liquidacion.Proponer(1, Galeria, [mixto]);
        Ui.Ok($"Liquidación de la galería, sin esperar a Musa → {Ui.Dinero(liquidacion.Valor!.Total)} (propuesta; la firma sigue siendo humana)");

        Ui.Paso("Viernes · Musa despacha la suya");
        await servicio.EnviarSubPedidoAsync(926, Vendedor.MusaId, ct);
        await bus.EsperarInactivoAsync(ct);
        Mostrar(mixto);
        Ui.Nota("PedidoEnviado salió UNA vez y al final: el Inventario, la Curación y las escenas 1–24 no se enteraron de que ahora hay partes.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Pedido.EnviarSubPedido y EnviadoEnParte, la hormona SubPedidoEnviado, ServicioPedidos.EnviarSubPedidoAsync, esta escena");
        Ui.Info("Ajustado:   SubPedido.Estado (opcional, al final); Enviar() despacha lo que falte; Liquidacion mira el estado del sub-pedido");
        Ui.Ok("Sin tocar:  EstadoPedido, EstadoCambiado, PedidoEnviado, el Inventario y los demás receptores");

        Ui.Paso("La base (expandir)");
        Ui.Info("1. SubPedidos (PedidoID, VendedorID, Estado, FechaEnvio NULL, Guia NULL), PK (PedidoID, VendedorID)");
        Ui.Info("2. Rellenar: una fila por pedido existente, VendedorID = 1 y el mismo Estado del pedido");
        Ui.Info("3. Pedidos.Estado se sigue escribiendo, en la MISMA transacción que la última fila de SubPedidos que sale");
        Ui.Nota("Pendiente (escrito): cancelar o devolver una parte es un reembolso parcial, un movimiento nuevo (G10 para el cliente).");
    }

    private static void Mostrar(Pedido p) =>
        Ui.Info($"Pedido #{p.PedidoId}: {p.Estado}{(p.EnviadoEnParte ? " (enviado en parte)" : "")} · "
                + string.Join(" · ", p.SubPedidos.Select(s => $"vendedor #{s.VendedorId}: {s.Estado}")));
}
