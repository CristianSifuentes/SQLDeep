using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E10_Acoplamiento(ServicioPedidos pedidos, IBusDeEventos bus, ProgramaLealtad lealtad,
                                     ILectorCatalogo catalogo) : IEscena
{
    private static bool _lealtadConectada;

    public int Numero => 10;
    public string Titulo => "Bajo acoplamiento y alta cohesión";
    public string Idea => "Cada módulo hace una cosa completa (cohesión) y sabe lo mínimo de los demás (acoplamiento).";
    public string Analogia => "Un órgano tiene todo lo que necesita para su función y se comunica con los demás solo por sangre y nervios.";
    public (string, string) Entrevista => (
        "¿Cómo mides o detectas acoplamiento alto?",
        "Un cambio en A obliga a cambiar B, C y D; muchos 'new' de clases concretas; constructores con 8 dependencias; "
        + "módulos que se llaman en círculo. Lo bajo con interfaces, eventos y fronteras claras entre módulos.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("¿De quién depende cada célula? (leído por reflexión de los constructores)");
        foreach (var tipo in new[] { typeof(ServicioPedidos), typeof(Inventario), typeof(Notificaciones), typeof(ProgramaLealtad) })
        {
            var deps = tipo.GetConstructors().Single().GetParameters().Select(p => p.ParameterType.Name).ToList();
            Ui.Info($"{tipo.Name,-16} → {(deps.Count == 0 ? "(nada)" : string.Join(", ", deps))}");
        }
        Ui.Nota("Ventas no conoce a Inventario, Notificaciones ni Lealtad: solo publica hechos en el bus.");

        Ui.Paso("Llega un requisito nuevo: un programa de puntos. Se agrega SIN tocar ServicioPedidos");
        if (!_lealtadConectada)
        {
            bus.Suscribir<PedidoCreado>("Lealtad", lealtad.AlCrearseUnPedido);
            _lealtadConectada = true;
        }
        Ui.Info("bus.Suscribir<PedidoCreado>(\"Lealtad\", lealtad.AlCrearseUnPedido);   ← la única línea nueva");

        var r = await pedidos.CrearAsync(new SolicitudPedido(94, 1, 1, [(1, 1), (24, 1)]), ct);
        if (!r.Exito) { Ui.Mal(r.Error!); return; }
        Ui.Ok($"Pedido #{r.Valor!.PedidoId} de la clienta VIP 94 por {Ui.Dinero(r.Valor.Total)}");
        await bus.EsperarInactivoAsync(ct);

        Ui.Paso("Cambiar la fuente de datos tampoco toca la lógica");
        Ui.Info($"Catálogo actual: {catalogo.Origen}");
        Ui.Info("export MUSA_CONN=\"Server=localhost,1433;Database=Musa;User Id=sa;Password=***;TrustServerCertificate=True\"");
        Ui.Nota("Con esa variable, Program.cs registra CatalogoSqlServer; las 11 escenas corren igual contra la base real.");
    }
}
