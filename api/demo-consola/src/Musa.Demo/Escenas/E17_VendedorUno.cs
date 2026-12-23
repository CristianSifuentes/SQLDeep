using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E17_VendedorUno(ILectorVendedores lectorVendedores, ILectorVariantes lectorVariantes) : IEscena
{
    public int Numero => 17;
    public string Titulo => "Musa, vendedor #1: de tienda a plataforma sin reescribir el pedido";
    public string Idea => "Una plataforma tiene tres partes: comprador, vendedor y Musa. Lo de hoy es el caso más simple: un solo vendedor, Musa.";
    public string Analogia => "Endosimbiosis: las mitocondrias conservan su propio ADN dentro de la célula anfitriona. Cada galería conserva lo suyo; solo intercambian por la membrana.";
    public (string, string) Entrevista => (
        "Tu e-commerce quiere ser marketplace. ¿Reescribes el pedido?",
        "No. Agrego el vendedor y hago que mi tienda sea el vendedor #1: todo lo existente le pertenece y no cambia de significado. "
        + "El cliente paga un pedido; cada vendedor ve y prepara solo su sub-pedido. La comisión es el nuevo modelo de negocio, "
        + "y comisión + lo que se liquida suma exactamente el subtotal. La liquidación mueve dinero de terceros: va al final, con aprobación humana.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var vendedores = (await lectorVendedores.VendedoresAsync(ct)).ToDictionary(v => v.VendedorId);
        var variantes = (await lectorVariantes.VariantesAsync(ct)).ToDictionary(v => v.VarianteId);

        Ui.Paso("Caso más simple: todo lo que existe es del vendedor #1");
        Ui.Info($"{variantes.Count} variantes · {variantes.Values.Count(v => v.VendedorId == Vendedor.MusaId)} son de «{vendedores[Vendedor.MusaId].Nombre}» (comisión {vendedores[Vendedor.MusaId].TasaComision:P0})");
        var deSiempre = new Pedido(907, 8, 4, 4, DateTime.Now);
        deSiempre.AgregarLinea(variantes[22], 2);
        deSiempre.AgregarLinea(variantes[1], 1);
        var unico = UnSoloSubPedido(deSiempre.SubPedidos);
        Ui.Ok($"Un pedido de siempre → {deSiempre.SubPedidos.Count} sub-pedido, de {vendedores[unico.VendedorId].Nombre}, por {Ui.Dinero(unico.Subtotal)} = el total de siempre");

        Ui.Paso("Llega una galería: la misma xilografía, enmarcada, la ofrece otro vendedor");
        var galeria = vendedores[VendedoresEnMemoria.GaleriaDeEjemplo];
        var enmarcada = new Variante(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
                                     new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3,
                                     VendedorId: galeria.VendedorId);
        Ui.Info($"{galeria.Nombre}: comisión {galeria.TasaComision:P0} · variante #{enmarcada.VarianteId} {enmarcada.Descripcion} {Ui.Dinero(enmarcada.Precio)}");
        Ui.Nota("La galería, su comisión y su precio son un EJEMPLO. Lo real llegaría por un alta de vendedores, no escrito en el código.");

        var mixto = new Pedido(908, 8, 4, 4, DateTime.Now);
        mixto.AgregarLinea(variantes[22], 1);
        mixto.AgregarLinea(variantes[33], 1);
        mixto.AgregarLinea(enmarcada, 1);
        Ui.Info($"El cliente paga UN pedido: #{mixto.PedidoId} por {Ui.Dinero(mixto.TotalConMoneda)}");

        Ui.Paso("Cada vendedor ve su sub-pedido; la plataforma cobra su comisión");
        foreach (var sub in mixto.SubPedidos)
        {
            var v = vendedores[sub.VendedorId];
            var comision = v.ComisionSobre(sub.Subtotal);
            Ui.Ok($"{v.Nombre,-32} {sub.Lineas.Count} línea(s) · subtotal {Ui.Dinero(sub.Subtotal),9} · comisión Musa {Ui.Dinero(comision),8} · a liquidar {Ui.Dinero(sub.Subtotal - comision),9}");
            foreach (var l in sub.Lineas)
                Ui.Info($"      #{l.VarianteId,-5} {l.Descripcion} ×{l.Cantidad}");
        }
        var sumaSub = mixto.SubPedidos.Select(s => s.Subtotal).Aggregate((a, b) => a + b);
        Ui.Ok($"Invariante: la suma de los sub-pedidos ({Ui.Dinero(sumaSub)}) = el subtotal del pedido ({Ui.Dinero(mixto.SubtotalConMoneda)})");
        Ui.Info($"Lo que ve la galería: {mixto.SubPedidoDe(galeria.VendedorId)!.Lineas.Count} línea · lo que ve de Musa: nada (SubPedidoDe solo devuelve lo suyo)");

        Ui.Paso("Lo que este paso NO decide (escrito, no escondido)");
        Ui.Nota("G7 · ¿Quién absorbe el descuento por tipo de cliente: Musa o el vendedor? Provisional: Musa; la comisión se calcula antes del descuento.");
        Ui.Nota("R16 · Pedidos.SucursalID y EmpleadoID son NOT NULL: suponen que vende Musa y que un empleado registra. Una venta en línea a una galería no los tiene.");
        Ui.Nota("R17 · El estado es del pedido entero; en una plataforma cada vendedor envía por separado (estado por sub-pedido). Después.");
        Ui.Nota("R4 · Liquidar a la galería mueve dinero de terceros: bandeja de salida + aprobación humana (escena 22). Aquí solo se calcula.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Vendedor, SubPedido, ILectorVendedores, VendedoresEnMemoria, Pedido.SubPedidos y SubPedidoDe, esta escena");
        Ui.Info("Ajustado:   Variante.VendedorId y DetallePedido.VendedorId (opcionales, al final, por defecto Musa) y 1 línea en Program.cs");
        Ui.Ok("Sin tocar:  ServicioPedidos, descuentos, envío, el bus, los receptores y las escenas 1–16");

        Ui.Paso("La base, en dos despliegues (expandir y contraer)");
        Ui.Info("1. Vendedores (VendedorID, Nombre, PaisID, TasaComision) con la fila 1 = Musa");
        Ui.Info("2. Sucursales.VendedorID, Variantes.VendedorID y DetallePedidos.VendedorID con DEFAULT 1 (el caso de hoy)");
        Ui.Info("3. Contraer: SucursalID y EmpleadoID pasan al sub-pedido de Musa y dejan de ser obligatorios en Pedidos (R16)");
    }

    private static SubPedido UnSoloSubPedido(IReadOnlyList<SubPedido> subPedidos) =>
        subPedidos.Count == 1 ? subPedidos[0] : throw new InvalidOperationException("Un pedido de siempre debería tener un solo sub-pedido.");
}
