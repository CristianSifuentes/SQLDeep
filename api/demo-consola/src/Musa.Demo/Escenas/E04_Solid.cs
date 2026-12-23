using System.Reflection;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E04_Solid(ILectorCatalogo catalogo, IEnumerable<IReglaDescuento> reglas) : IEscena
{
    public int Numero => 4;
    public string Titulo => "SOLID en Musa";
    public string Idea => "Cinco reglas para que el código cambie en un solo lugar y sin miedo.";
    public string Analogia => "Cada órgano una función (S), crecer sin operar (O), un trasplante compatible funciona igual (L), receptores específicos (I), el cuerpo depende de funciones, no de un órgano concreto (D).";
    public (string, string) Entrevista => (
        "Dame un ejemplo real de violar Liskov.",
        "Una subclase que compila pero rompe el contrato del padre: Cuadrado : Rectangulo que cambia el alto al "
        + "cambiar el ancho, o aquí una regla de descuento que devuelve más que el subtotal.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("S · Responsabilidad única: cada clase tiene UNA razón para cambiar");
        Ui.Info("Pedido               → cambian las reglas del pedido");
        Ui.Info("CalculadoraDescuentos→ cambia cómo se ELIGE la regla");
        Ui.Info("DescuentoPremium     → cambia el % Premium");
        Ui.Info("PedidosEnMemoria     → cambia dónde se guarda");
        Ui.Info("ServicioPedidos      → cambia el flujo del caso de uso");

        Ui.Paso("O · Abierto/cerrado: VIP se agregó con una clase nueva, sin tocar las anteriores");
        foreach (var r in reglas)
            Ui.Info($"tipo {r.TipoClienteId}: {r.Descripcion}");

        Ui.Paso("L · Liskov: toda IReglaDescuento debe cumplir 0 ≤ descuento ≤ subtotal");
        var piedra = (await catalogo.ProductosAsync(ct)).First(p => p.ProductoId == 12);
        foreach (IReglaDescuento regla in new IReglaDescuento[] { new DescuentoVip(), new PromoMalHecha() })
        {
            var pedido = new Pedido(903, 94, 1, 1, DateTime.Now);
            pedido.AgregarLinea(piedra, 1); // $249.99
            var r = pedido.AplicarDescuento(regla.Calcular(pedido.Subtotal));
            if (r.Exito) Ui.Ok($"{regla.GetType().Name}: total {Ui.Dinero(pedido.Total)}");
            else Ui.Mal($"{regla.GetType().Name}: {r.Error}");
        }
        Ui.Nota("PromoMalHecha compila, pero no es sustituible: la membrana del Pedido la rechaza.");

        Ui.Paso("I · Segregación: dos interfaces pequeñas en vez de una gorda");
        foreach (var i in new[] { typeof(ILectorCatalogo), typeof(IRepositorioPedidos) })
        {
            var metodos = i.GetMethods().Where(m => !m.IsSpecialName).Select(m => m.Name).ToList();
            Ui.Info($"{i.Name,-20} {metodos.Count} métodos: {string.Join(", ", metodos)}");
        }

        Ui.Paso("D · Inversión de dependencias: el constructor de ServicioPedidos solo pide abstracciones");
        var parametros = typeof(ServicioPedidos).GetConstructors().Single().GetParameters();
        foreach (var p in parametros)
            Ui.Info($"{p.ParameterType.Name,-22} {(p.ParameterType.IsInterface || p.ParameterType.IsAbstract ? "abstracción ✓" : "clase de dominio/servicio")}");
        Ui.Info($"Implementación concreta del catálogo hoy: {catalogo.GetType().Name}");
    }
}
