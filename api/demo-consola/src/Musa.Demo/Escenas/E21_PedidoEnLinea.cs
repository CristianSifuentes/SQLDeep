using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E21_PedidoEnLinea(ServicioPedidos pedidos, ILectorCatalogo catalogo, ILectorVariantes lectorVariantes,
                                      IRepositorioPedidos repositorio) : IEscena
{
    public int Numero => 21;
    public string Titulo => "Pedidos en línea: sin sucursal ni empleado, sin desaparecer de los reportes (R16)";
    public string Idea => "La base suponía que toda venta ocurre en un local con un empleado. Se relaja con una regla clara (los dos o ninguno) y se protegen los reportes.";
    public string Analogia => "Una célula que también absorbe por difusión, sin transportador: la señal entra igual, y quien la mide no puede contar solo lo que pasó por la proteína.";
    public (string, string) Entrevista => (
        "Una columna NOT NULL tiene que volverse opcional. ¿Qué te preocupa?",
        "Menos la columna que lo que depende de ella. Pongo una regla explícita (sucursal y empleado van juntos o no va ninguno: un CHECK) "
        + "y reviso los reportes: un INNER JOIN con Sucursales hace desaparecer los pedidos en línea sin dar ningún error. "
        + "Los paso a LEFT JOIN con una fila propia y lo vigilo con una prueba: la suma del reporte es la suma de los pedidos.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · el supuesto «siempre vende Musa en un local»");
        Ui.Info("Base:    Pedidos.SucursalID y Pedidos.EmpleadoID son NOT NULL (los 200 pedidos de Musa los tienen)");
        Ui.Info("Código:  Pedido(int sucursalId, int empleadoId) · SolicitudPedido igual · escena 13: ventas por rama del organigrama");
        Ui.Nota("Un pedido en línea a una galería (escena 17) no ocurre en ningún local ni lo registra un empleado de Musa.");

        Ui.Paso("Caso más simple: los pedidos de siempre son de mostrador");
        var deMostrador = await pedidos.CrearAsync(new SolicitudPedido(8, 4, 4, [(22, 1)]), ct);
        Ui.Ok($"Pedido #{deMostrador.Valor!.PedidoId} · sucursal {deMostrador.Valor.SucursalId} · empleado {deMostrador.Valor.EmpleadoId} · mostrador: {deMostrador.Valor.EsDeMostrador}");

        Ui.Paso("Nuevo: un pedido en línea (sucursal y empleado nulos, los dos)");
        var enLinea = await pedidos.CrearAsync(new SolicitudPedido(6, null, null, [(2, 1), (33, 1)]), ct);
        Ui.Ok($"Pedido #{enLinea.Valor!.PedidoId} · sucursal — · empleado — · mostrador: {enLinea.Valor.EsDeMostrador} · total {Ui.Dinero(enLinea.Valor.TotalConMoneda)}");
        var mitad = await pedidos.CrearAsync(new SolicitudPedido(6, 4, null, [(2, 1)]), ct);
        Ui.Mal($"Sucursal sin empleado → {mitad.Error}");
        try { _ = new Pedido(999, 6, 4, null, DateTime.Now); }
        catch (ArgumentException ex) { Ui.Mal($"new Pedido(… sucursal 4, empleado null …) → lanza: {ex.Message}"); }
        Ui.Nota("En el caso de uso es una regla de negocio (Resultado); en el constructor, un error de programación (lanza), como un CHECK.");

        Ui.Paso("Y con una galería: en línea es la forma natural");
        var variantes = (await lectorVariantes.VariantesAsync(ct)).ToDictionary(v => v.VarianteId);
        var mixto = Pedido.EnLinea(912, 8, DateTime.Now);
        mixto.AgregarLinea(variantes[22], 1);
        mixto.AgregarLinea(new Variante(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
            new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: 2), 1);
        Ui.Ok($"Pedido.EnLinea #{mixto.PedidoId}: {mixto.SubPedidos.Count} sub-pedidos (Musa y la galería de ejemplo), sin local ni empleado");

        Ui.Paso("El riesgo escondido: los reportes");
        var sucursales = await catalogo.SucursalesAsync(ct);
        var todos = repositorio.Todos();
        var interno = ReporteVentasPorSucursal.ConJoinInterno(todos, sucursales);
        var izquierdo = ReporteVentasPorSucursal.Calcular(todos, sucursales);
        Ui.Mal($"INNER JOIN:  {interno.Sum(r => r.Pedidos)} de {todos.Count} pedidos · {Ui.Dinero(interno.Sum(r => r.Total))} de {Ui.Dinero(todos.Sum(p => p.Total))} → los pedidos en línea desaparecen, sin error");
        Ui.Ok($"LEFT JOIN:   {izquierdo.Sum(r => r.Pedidos)} de {todos.Count} pedidos · {Ui.Dinero(izquierdo.Sum(r => r.Total))}");
        foreach (var (sucursal, n, total) in izquierdo)
            Ui.Info($"   {sucursal,-32} {n,3} pedidos  {Ui.Dinero(total),12}");
        Ui.Nota("Escena 13 (ventas por rama del organigrama): un pedido en línea no es de ningún empleado y no se suma a ninguna rama. Es correcto, pero hay que saberlo.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Pedido.EnLinea, EsDeMostrador, ReporteVentasPorSucursal (con su versión ✗ para comparar), esta escena");
        Ui.Info("Ajustado:   Pedido.SucursalId/EmpleadoId y SolicitudPedido a int? con la regla «los dos o ninguno»; ServicioPedidos la valida");
        Ui.Ok("Sin tocar:  quienes pasan sucursal y empleado (escenas 1–20 y sus pruebas): un int entra donde se espera int?");

        Ui.Paso("La base, en un solo despliegue (relajar no requiere migrar datos)");
        Ui.Info("1. ALTER COLUMN SucursalID / EmpleadoID NULL");
        Ui.Info("2. CHECK ((SucursalID IS NULL AND EmpleadoID IS NULL) OR (SucursalID IS NOT NULL AND EmpleadoID IS NOT NULL))");
        Ui.Info("3. ANTES de desplegar: buscar cada INNER JOIN Sucursales/Empleados en reportes y vistas, y decidir LEFT JOIN o filtro explícito");
        Ui.Nota("Pendiente: el envío de un pedido en línea sale desde el país del VENDEDOR, no de una sucursal (EnvioInternacional usa la sucursal).");
    }
}
