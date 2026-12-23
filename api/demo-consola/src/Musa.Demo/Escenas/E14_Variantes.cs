using System.Text.RegularExpressions;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed partial class E14_Variantes(ILectorCatalogo catalogo, ILectorVariantes variantes, ServicioPedidos pedidos,
                                          IBusDeEventos bus, Inventario inventario) : IEscena
{
    public int Numero => 14;
    public string Titulo => "Llega la variante: vender formatos y ediciones sin reescribir la tienda";
    public string Idea => "El producto es la idea; la variante es lo que se vende. El caso viejo pasa a ser el caso más simple del modelo nuevo.";
    public string Analogia => "Un gen, varias isoformas: el mismo gen (producto) se expresa como proteínas distintas (A4, A3, original, lámina) sin mutar el genoma.";
    public (string, string) Entrevista => (
        "Vendes piezas únicas y mañana quieren tallas. ¿Por qué no una columna Talla en Productos?",
        "Porque la talla es UN atributo de UNA línea de negocio; lo que se vende es la variante, con su precio, stock y SKU. "
        + "La pieza única es una variante que hereda el id del producto: pedidos, escenas e inventario no cambian, "
        + "y la base migra con expandir y contraer sin dejar de vender. Antes de tocar nada, fijo lo actual con pruebas.");

    [GeneratedRegex(@"\b(A\d|\d+x\d+|x\d+|\d+ Colores)\b")]
    private static partial Regex VarianteEscondida();

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var productos = await catalogo.ProductosAsync(ct);
        var todas = await variantes.VariantesAsync(ct);

        Ui.Paso("Auditoría · Musa ya escondía variantes en el NOMBRE del producto");
        foreach (var p in productos.Where(p => VarianteEscondida().IsMatch(p.NombreProducto)))
            Ui.Info($"#{p.ProductoId,-3} {p.NombreProducto,-34} ← «{VarianteEscondida().Match(p.NombreProducto).Value}» es un atributo, no parte del nombre");
        Ui.Nota("Hoy, para vender el bloc en A3, habría que dar de alta OTRO producto con otro nombre.");

        Ui.Paso($"Expandir · {productos.Count} productos → {todas.Count} variantes");
        Ui.Info($"{todas.Count(v => v.HeredaElId)} variantes heredan el id de su producto (lo de siempre) · "
                + $"{todas.Count(v => !v.HeredaElId)} son nuevas, desde la #{VariantesEnMemoria.PrimeraNueva}");
        foreach (var grupo in todas.GroupBy(v => v.ProductoId).Where(g => g.Count() > 1))
        {
            Ui.Info($"Producto #{grupo.Key}:");
            foreach (var v in grupo)
                Ui.Info($"   variante #{v.VarianteId,-5} {v.Sku,-16} {v.Descripcion,-52} {Ui.Dinero(v.Precio),10} · stock {v.Stock}");
        }
        Ui.Nota("Dato real de Musa: el óleo «original» tiene stock 399 y la categoría dice \"obras originales\". "
                + "Es una pregunta para el cliente (Descubrimiento), no un if en el código.");

        Ui.Paso("La membrana del Pedido acepta el mensaje viejo y el nuevo");
        var bloc = productos.Single(p => p.ProductoId == 22);
        var porId = todas.ToDictionary(v => v.VarianteId);
        var pedido = new Pedido(905, 6, 5, 5, DateTime.Now);
        pedido.AgregarLinea(bloc, 1);           // como en las escenas 1 y 2
        pedido.AgregarLinea(porId[22], 1);      // la misma variante, mensaje nuevo → la misma línea
        pedido.AgregarLinea(porId[1001], 1);    // un formato que antes no existía → otra línea
        foreach (var l in pedido.Lineas)
            Ui.Ok($"producto #{l.ProductoId} · variante #{l.VarianteId,-5} {l.Descripcion,-42} ×{l.Cantidad} {Ui.Dinero(l.PrecioUnitario),10}");
        Ui.Nota("Antes las líneas se juntaban por ProductoId: el A4 y el A3 habrían sido UNA línea con el precio equivocado.");
        Ui.Nota("La primera línea conserva el nombre viejo («… A4»): la foto es la del mensaje que la creó. Al contraer, el producto deja de llevar el formato en el nombre.");

        Ui.Paso("El caso de uso completo: venta → hormona → inventario por variante");
        int[] vigiladas = [22, 1001, 1003];
        var antes = new Dictionary<int, int>();
        foreach (var id in vigiladas) antes[id] = await inventario.StockDeAsync(id, ct);

        var r = await pedidos.CrearAsync(new SolicitudPedido(6, 5, 5, [(22, 1), (1001, 1), (1003, 1)]), ct);
        if (!r.Exito) { Ui.Mal(r.Error!); return; }
        await bus.EsperarInactivoAsync(ct);
        var envio = await pedidos.EnviarAsync(r.Valor!.PedidoId, ct);
        if (!envio.Exito) { Ui.Mal(envio.Error!); return; }
        await bus.EsperarInactivoAsync(ct);

        Ui.Ok($"Pedido #{r.Valor.PedidoId} · {r.Valor.Lineas.Count} líneas · total {Ui.Dinero(r.Valor.Total)}");
        foreach (var id in vigiladas)
            Ui.Info($"stock variante #{id,-5} {porId[id].Descripcion,-52} {antes[id]} → {await inventario.StockDeAsync(id, ct)}");
        Ui.Nota("PedidoEnviado trae Lineas (como siempre) y Variantes (nuevo, opcional al final). Un receptor viejo no se entera.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Variante, ILectorVariantes, VariantesEnMemoria, AgregarLinea(Variante), PedidoEnviado.Variantes, esta escena");
        Ui.Info("Ajustado:   DetallePedido (+VarianteId, Descripcion), ServicioPedidos (resuelve variantes), Inventario (stock por variante), 1 línea en Program.cs");
        Ui.Ok("Sin tocar:  Producto, ILectorCatalogo, CatalogoSqlServer, Descuentos, Envío, Notificaciones, Lealtad, Analítica, BusEnMemoria y las escenas 1–13");
        Ui.Ok("Las pruebas de caracterización escritas ANTES del cambio siguen en verde: dotnet test");

        Ui.Paso("La base, en dos despliegues (expandir y contraer): nunca se deja de vender");
        Ui.Info("1. Crear Variantes (VarianteID, ProductoID FK, SKU único, Atributos, Precio, Stock, Activo)");
        Ui.Info("2. Rellenar una variante por producto con VarianteID = ProductoID; el contador sigue en 1001");
        Ui.Info("3. DetallePedidos.VarianteID que acepta nulos + FK, rellenada con ProductoID");
        Ui.Info("4. Desplegar este código: precio y stock se leen de Variantes");
        Ui.Info("5. Contraer: VarianteID NOT NULL, UNIQUE (PedidoID, VarianteID) en lugar de (PedidoID, ProductoID), quitar Productos.Precio y Stock");
        Ui.Nota("Lo que NO resuelve: una foto numerada 7/25 no es una variante, es un EJEMPLAR. Queda en \"después\", escrito.");
    }
}
