using System.Text;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E33_ContratoHormonas : IEscena
{
    public int Numero => 33;
    public string Titulo => "El contrato de las hormonas: lo que viaja ya no lo decide el serializador";
    public string Idea => "Mientras todo vivía en un proceso, el contrato era el tipo de C#. En el cable, el contrato es un documento: se escribe a mano, se versiona, y el lector entiende también lo que ya estaba en las colas.";
    public string Analogia => "Un receptor de membrana reconoce la forma de la molécula, no quién la fabricó. Si la célula cambia su receta interna, la molécula que suelta tiene que seguir teniendo la misma forma.";
    public (string, string) Entrevista => (
        "Tienes consumidores en producción y necesitas cambiar un evento. ¿Cómo lo haces sin romperlos?",
        "El contrato es explícito y está documentado (AsyncAPI), con ejemplos grabados y una prueba que exige producirlos byte a byte. "
        + "Solo agrego campos opcionales; los lectores son tolerantes e ignoran lo que no conocen. Renombrar o quitar algo es un evento "
        + "nuevo, no una versión. Y el día del despliegue quedan mensajes viejos en las colas: los grabo y pruebo que el lector nuevo los entiende.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · v0, lo que publicaba la escena 30 (grabado, no inventado)");
        Ui.Info(ContratosGrabados.Leer("hormona-PedidoEnviado.v0.json"));
        Ui.Info(ContratosGrabados.Leer("hormona-PedidoCreado.v0.json"));
        Ui.Mal("Item1/Item2: el consumidor tiene que adivinar cuál es el producto y cuál la cantidad");
        Ui.Mal("TotalConMoneda viajaba sin que nadie lo decidiera: era una propiedad calculada del tipo de C#");
        Ui.Mal("Renombrar una propiedad en C# habría cambiado el mensaje sin que ninguna prueba lo notara");

        Ui.Paso("v1, escrito a mano campo por campo (ContratoHormonas)");
        Ui.Ok(ContratosGrabados.Leer("hormona-PedidoEnviado.v1.json"));
        Ui.Ok(ContratosGrabados.Leer("hormona-PedidoCreado.v1.json"));
        Ui.Info("Sobre: Type = «musa.pedido.enviado» · encabezado musa-version = 1 · MessageId = eventoId · routing key sin cambios");

        Ui.Paso("El día del despliegue: en la cola hay de las dos");
        foreach (var version in new[] { "v0", "v1" })
        {
            var e = (PedidoEnviado)ContratoHormonas.Leer(typeof(PedidoEnviado),
                Encoding.UTF8.GetBytes(ContratosGrabados.Leer($"hormona-PedidoEnviado.{version}.json")));
            Ui.Ok($"{version} → PedidoEnviado #{e.PedidoId}: líneas {string.Join(", ", e.Lineas.Select(l => $"{l.ProductoId}×{l.Cantidad}"))} · variantes {string.Join(", ", e.Variantes!.Select(v => $"{v.VarianteId}×{v.Cantidad}"))}");
        }
        Ui.Nota("Probado también contra RabbitMQ real: un cuerpo v0 publicado como lo haría la versión anterior lo lee el consumidor nuevo (MensajesViejosTests).");

        Ui.Paso("Las reglas, escritas en docs/asyncapi.yaml");
        Ui.Ok("Agregar un campo opcional: compatible (el lector ignora lo que no conoce; probado con un «v2» construido)");
        Ui.Mal("Renombrar, quitar o cambiar el significado de un campo: NO es una versión, es una hormona nueva con otro nombre");
        Ui.Ok("Falta algo obligatorio: el sobre es ilegible → mensajes muertos sin gastar reintentos");
        Ui.Ok("El escritor tiene que producir hormona-*.v1.json byte a byte: cambiar el contrato obliga a regrabar, y eso se ve en el diff");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   ContratoHormonas, las grabaciones v0 y v1, docs/asyncapi.yaml, ContratoHormonasTests, MensajesViejosTests, esta escena");
        Ui.Info("Ajustado:   BusRabbitMq escribe y lee con el contrato (y ya no usa el serializador directo)");
        Ui.Ok("Sin tocar:  las hormonas de C#, los receptores, el bus en memoria y las escenas 1–32");
        Ui.Nota("Lo que esto habilita: Musa.Notificaciones podría depender solo del contrato, no del proyecto entero del demo (escena 32).");
        return Task.CompletedTask;
    }
}
