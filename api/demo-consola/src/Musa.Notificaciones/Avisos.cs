using Musa.Contratos;
using Musa.Plataforma;

namespace Musa.Notificaciones;

// Escena 36 · el código PROPIO de Notificaciones. Antes reusaba la clase del demo (escena 32); ahora el servicio es dueño de
// lo suyo y solo comparte el contrato. El demo conserva su copia en proceso: cuando este servicio sea el único que avisa,
// el demo borra la suya (estrangulamiento). Hasta entonces hay dos, y está escrito.

/// <summary>Lo que Notificaciones necesita saber de un cliente para avisarle. No es el Cliente del catálogo: es SU modelo.</summary>
public sealed record Destinatario(int ClienteId, string Nombre);

public interface IDirectorioDeClientes
{
    Destinatario? Buscar(int clienteId);
}

/// <summary>
/// Copia PROPIA de los datos de referencia (las filas reales de los clientes de Musa, solo id y nombre). En producción sería
/// una proyección alimentada por eventos (ClienteRegistrado, ClienteActualizado) o una lectura de la base de clientes:
/// lo que nunca sería es una referencia al código de otro proceso.
/// </summary>
public sealed class DirectorioEnMemoria : IDirectorioDeClientes
{
    private static readonly Dictionary<int, Destinatario> Clientes = new Destinatario[]
    {
        new(2, "Florencia"), new(6, "Agustina"), new(8, "Luciana"), new(16, "Jimena"), new(21, "Antonio"),
        new(33, "Santiago"), new(42, "Renata"), new(71, "Emilio"), new(94, "Valentina"),
    }.ToDictionary(d => d.ClienteId);

    public Destinatario? Buscar(int clienteId) => Clientes.GetValueOrDefault(clienteId);
}

/// <summary>Un canal de aviso. Hoy, la consola; mañana SMTP o la API de WhatsApp, sin que el receptor se entere.</summary>
public interface ICanal
{
    void Enviar(Destinatario destinatario, string texto);
}

public sealed class EmailEnConsola : ICanal
{
    public void Enviar(Destinatario d, string texto) => Ui.Info($"📧 [Email] cliente {d.ClienteId}: {texto}");
}

public sealed class WhatsAppEnConsola : ICanal
{
    public void Enviar(Destinatario d, string texto) => Ui.Info($"📱 [WhatsApp] cliente {d.ClienteId}: {texto}");
}

/// <summary>El receptor: escucha PedidoCreado (del contrato) y avisa por cada canal. Mismo texto que la célula del demo.</summary>
public sealed class AvisosDePedido(IDirectorioDeClientes directorio, IEnumerable<ICanal> canales)
{
    public Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        var destinatario = directorio.Buscar(e.ClienteId) ?? throw new FallaPermanente($"el cliente {e.ClienteId} no existe");
        Ui.Hormona($"Notificaciones ← PedidoCreado #{e.PedidoId}");
        if (System.Diagnostics.Activity.Current is { } traza) Ui.Info($"   traza {traza.TraceId} · tramo padre {traza.ParentSpanId}"); // escena 42
        var texto = $"Hola {destinatario.Nombre}, recibimos tu pedido #{e.PedidoId} por {Ui.Dinero(e.TotalConMoneda)}. — Musa, arte en línea";
        foreach (var canal in canales) canal.Enviar(destinatario, texto);
        return Task.CompletedTask;
    }
}
