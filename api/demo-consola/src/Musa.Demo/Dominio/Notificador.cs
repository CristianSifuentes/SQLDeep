namespace Musa.Demo.Dominio;

/// <summary>
/// Clase abstracta = esqueleto con código y estado compartidos (patrón Template Method).
/// Notificar() es igual para todos; solo Enviar() cambia por canal.
/// </summary>
public abstract class Notificador
{
    private int _enviados;

    public int Enviados => _enviados;
    public abstract string Canal { get; }

    public void Notificar(Cliente cliente, string mensaje)
    {
        var texto = $"Hola {cliente.Nombre}, {mensaje}. — Musa, arte en línea";
        Enviar(cliente, texto);
        Interlocked.Increment(ref _enviados);
    }

    protected abstract void Enviar(Cliente cliente, string texto);
}

/// <summary>
/// Puertos: el dominio dice QUÉ entregar; la infraestructura decide CÓMO (la consola hoy; SMTP o la API de WhatsApp mañana).
/// En un sistema real recibirían la dirección o el teléfono, que el Cliente del demo no tiene.
/// </summary>
public interface IPasarelaEmail { void Enviar(int clienteId, string texto); }

/// <inheritdoc cref="IPasarelaEmail"/>
public interface IPasarelaWhatsApp { void Enviar(int clienteId, string texto); }

public sealed class NotificadorEmail(IPasarelaEmail pasarela) : Notificador
{
    public override string Canal => "Email";
    protected override void Enviar(Cliente cliente, string texto) => pasarela.Enviar(cliente.ClienteId, texto);
}

public sealed class NotificadorWhatsApp(IPasarelaWhatsApp pasarela) : Notificador
{
    public override string Canal => "WhatsApp";
    protected override void Enviar(Cliente cliente, string texto) => pasarela.Enviar(cliente.ClienteId, texto);
}
