using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E01_AlanKay(ILectorCatalogo catalogo, IEnumerable<Notificador> canales) : IEscena
{
    public int Numero => 1;
    public string Titulo => "Alan Kay: objetos = células que se mandan mensajes";
    public string Idea => "Un objeto protege su estado y solo responde a mensajes; nadie le mete la mano.";
    public string Analogia => "El Pedido es una célula: la membrana decide qué entra; las líneas son su citoplasma.";
    public (string, string) Entrevista => (
        "¿Qué quiso decir Alan Kay con 'la gran idea es el mensaje'?",
        "Que lo importante no son las clases sino la comunicación: estado privado + mensajes + late binding. "
        + "Quien envía no sabe cómo responde el receptor; eso permite cambiar piezas sin romper el sistema.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var productos = (await catalogo.ProductosAsync(ct)).ToDictionary(p => p.ProductoId);
        var pedido = new Pedido(901, clienteId: 2, sucursalId: 3, empleadoId: 3, DateTime.Now);
        pedido.EstadoCambiado += (_, e) => Ui.Hormona($"La célula avisa: {e.Anterior} → {e.Nuevo}");

        Ui.Paso("Mensajes a la célula Pedido #901 de práctica (cliente 2, Sucursal Córdoba; no se guarda)");
        Mostrar("AgregarLinea(Óleo Atardecer, 1)", pedido.AgregarLinea(productos[1], 1));
        Mostrar("AgregarLinea(Bloc de Acuarela, -2)", pedido.AgregarLinea(productos[22], -2));
        Mostrar("AgregarLinea(Bloc de Acuarela, 3)", pedido.AgregarLinea(productos[22], 3));
        Mostrar("Enviar()", pedido.Enviar());
        Mostrar("AgregarLinea(Xilografía, 1) después de enviar", pedido.AgregarLinea(productos[33], 1));
        Mostrar("Completar()", pedido.Completar());
        Mostrar("Cancelar() un pedido completado", pedido.Cancelar());
        Ui.Info($"Estado final: {pedido.Estado} · {pedido.Lineas.Count} líneas · total {Ui.Dinero(pedido.Total)}");

        Ui.Paso("La membrana también protege desde el compilador");
        Ui.Info("pedido.Estado = EstadoPedido.Cancelado;  → no compila (set privado)");
        Ui.Info($"pedido.Lineas es {pedido.Lineas.GetType().Name}: se puede leer, no se puede hacer .Add()");

        Ui.Paso("Late binding: el MISMO mensaje, distinta respuesta según quién lo recibe");
        var cliente = (await catalogo.ClientesAsync(ct)).First(c => c.ClienteId == 2);
        foreach (var canal in canales)
            canal.Notificar(cliente, "tu obra va en camino");
        Ui.Nota("El código de arriba no sabe si habla con Email o WhatsApp: lo decide el objeto en tiempo de ejecución.");
    }

    private static void Mostrar(string mensaje, Resultado r)
    {
        if (r.Exito) Ui.Ok($"{mensaje} → aceptado");
        else Ui.Mal($"{mensaje} → rechazado: {r.Error}");
    }
}
