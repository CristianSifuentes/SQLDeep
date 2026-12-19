namespace Musa.Demo.Dominio;

// Escena 17 · de tienda a plataforma. Hoy Musa es el único que vende; mañana también galerías (Artsper) o boutiques (Farfetch).
// Caso más simple: Musa es el VENDEDOR #1. Todo lo que existe (variantes, sucursales, pedidos 1–200) le pertenece,
// así que nada de lo anterior cambia de significado.

/// <summary>
/// Quien vende. TasaComision es lo que Musa cobra por cada venta del vendedor (0 cuando el vendedor es Musa).
/// Una tienda gana por margen; una plataforma, por comisión y servicios: este campo es el cambio de modelo de negocio.
/// </summary>
public sealed record Vendedor(int VendedorId, string Nombre, int PaisId, decimal TasaComision)
{
    public const int MusaId = 1;

    /// <summary>Lo que Musa se queda. Redondeo a centavos; el resto es lo que se le liquida al vendedor.</summary>
    public Dinero ComisionSobre(Dinero subtotal) => new(Math.Round(subtotal.Monto * TasaComision, 2), subtotal.Moneda);
}

/// <summary>
/// La parte de un pedido que corresponde a un vendedor: sus líneas y su subtotal. El cliente paga UN pedido;
/// cada vendedor prepara y envía su sub-pedido. Hoy todo pedido tiene un solo sub-pedido: el de Musa.
/// Escena 25: Estado llegó opcional y al final (R17). Un sub-pedido usa los mismos estados que un pedido.
/// </summary>
public sealed record SubPedido(int VendedorId, IReadOnlyList<DetallePedido> Lineas, Dinero Subtotal,
                               EstadoPedido Estado = EstadoPedido.EnProceso);
