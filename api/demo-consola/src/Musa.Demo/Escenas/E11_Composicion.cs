using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E11_Composicion(ILectorCatalogo catalogo, CotizadorEnvio cotizador, IEnumerable<ICargoEnvio> cargos) : IEscena
{
    public int Numero => 11;
    public string Titulo => "Composición sobre herencia";
    public string Idea => "Arma el comportamiento juntando piezas pequeñas, en vez de heredar de un árbol cada vez más profundo.";
    public string Analogia => "Una célula no hereda 'célula-con-mitocondria-y-cilios': TIENE mitocondrias y TIENE cilios, y los combina.";
    public (string, string) Entrevista => (
        "¿Por qué se dice 'composición sobre herencia'?",
        "La herencia acopla al hijo con los detalles del padre y explota en combinaciones (Frágil×Internacional×Asegurado). "
        + "Componer piezas con una interfaz permite mezclarlas, cambiarlas en ejecución y probarlas solas. Heredo solo si hay un 'es-un' real y estable.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var productos = (await catalogo.ProductosAsync(ct)).ToDictionary(p => p.ProductoId);
        var clientes = (await catalogo.ClientesAsync(ct)).ToDictionary(c => c.ClienteId);
        var sucursales = (await catalogo.SucursalesAsync(ct)).ToDictionary(s => s.SucursalId);
        var paises = (await catalogo.PaisesAsync(ct)).ToDictionary(p => p.PaisId);

        Ui.Paso("✗ Con herencia necesitaríamos una clase por combinación");
        Ui.Mal("EnvioPintura → EnvioPinturaFragil → EnvioPinturaFragilInternacional → EnvioPinturaFragilInternacionalAsegurado…");
        Ui.Ok($"Con composición: {cargos.Count()} piezas ICargoEnvio que el cotizador combina solo");

        (int Producto, int Sucursal, int Cliente)[] casos = [(1, 3, 2), (22, 4, 8), (24, 1, 94)];
        foreach (var (productoId, sucursalId, clienteId) in casos)
        {
            var p = productos[productoId];
            var s = sucursales[sucursalId];
            var c = clientes[clienteId];
            var contexto = new ContextoEnvio(p, paises[s.PaisId], paises[c.PaisId]);

            Ui.Paso($"{p.NombreProducto} ({Ui.Dinero(p.Precio)}) · {s.NombreSucursal} ({paises[s.PaisId].CodigoPais}) → {c.NombreCompleto} ({paises[c.PaisId].CodigoPais})");
            var lineas = cotizador.Cotizar(contexto);
            foreach (var (cargo, monto) in lineas)
                Ui.Info($"{cargo,-42} {Ui.Dinero(monto),10}");
            Ui.Ok($"{"Total del envío",-42} {Ui.Dinero(lineas.Sum(l => l.Monto)),10}");
        }
        Ui.Nota("¿Promo de envío gratis en diciembre? Otra pieza ICargoEnvio con monto negativo; nada más cambia.");
    }
}
