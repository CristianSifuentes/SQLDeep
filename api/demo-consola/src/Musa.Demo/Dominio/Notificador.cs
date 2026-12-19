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

public sealed class NotificadorEmail : Notificador
{
    public override string Canal => "Email";
    protected override void Enviar(Cliente cliente, string texto) =>
        Ui.Info($"📧 [{Canal}] cliente {cliente.ClienteId}: {texto}");
}

public sealed class NotificadorWhatsApp : Notificador
{
    public override string Canal => "WhatsApp";
    protected override void Enviar(Cliente cliente, string texto) =>
        Ui.Info($"📱 [{Canal}] cliente {cliente.ClienteId}: {texto}");
}
