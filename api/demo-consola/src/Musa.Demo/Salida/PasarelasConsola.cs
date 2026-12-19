using Musa.Demo.Dominio;

namespace Musa.Demo.Salida;

// Adaptadores: implementan los puertos del dominio con la consola del demo.
// Cambiar a SMTP o a la API de WhatsApp es otra clase aquí y una línea en Program.cs; el dominio no se entera.

public sealed class EmailEnConsola : IPasarelaEmail
{
    public void Enviar(int clienteId, string texto) => Ui.Info($"📧 [Email] cliente {clienteId}: {texto}");
}

public sealed class WhatsAppEnConsola : IPasarelaWhatsApp
{
    public void Enviar(int clienteId, string texto) => Ui.Info($"📱 [WhatsApp] cliente {clienteId}: {texto}");
}
