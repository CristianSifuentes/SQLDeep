using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Caracterización de los avisos (escenas 2, 3 y 8): el texto exacto que ve el cliente y el contador heredado.
/// Se escribió ANTES de sacar la consola del dominio (R1). El cambio solo tocó el ARMADO (cada canal recibe su pasarela);
/// las expectativas son las mismas.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class NotificadorTests
{
    private static readonly Cliente Valentina = new(94, "Valentina", "Castro", 1, 4, "Córdoba");

    [Fact]
    public void Email_y_WhatsApp_dicen_exactamente_lo_mismo_que_en_la_escena_3()
    {
        var salida = Capturar(() =>
        {
            new NotificadorEmail(new EmailEnConsola()).Notificar(Valentina, "tu certificado de autenticidad está listo");
            new NotificadorWhatsApp(new WhatsAppEnConsola()).Notificar(Valentina, "tu certificado de autenticidad está listo");
        });

        Assert.Contains("📧 [Email] cliente 94: Hola Valentina, tu certificado de autenticidad está listo. — Musa, arte en línea", salida);
        Assert.Contains("📱 [WhatsApp] cliente 94: Hola Valentina, tu certificado de autenticidad está listo. — Musa, arte en línea", salida);
    }

    [Fact]
    public void Cada_canal_lleva_su_propio_contador()
    {
        var email = new NotificadorEmail(new EmailEnConsola());
        Capturar(() => { email.Notificar(Valentina, "uno"); email.Notificar(Valentina, "dos"); });

        Assert.Equal(2, email.Enviados);
        Assert.Equal(0, new NotificadorWhatsApp(new WhatsAppEnConsola()).Enviados);
    }

    [Fact] // Lo que R1 hace posible: probar el aviso sin consola, con una pasarela falsa
    public void El_dominio_entrega_el_texto_a_su_pasarela_sin_saber_que_hay_detras()
    {
        var pasarela = new PasarelaEnMemoria();

        new NotificadorEmail(pasarela).Notificar(Valentina, "tu pedido salió");

        var (clienteId, texto) = Assert.Single(pasarela.Entregados);
        Assert.Equal(94, clienteId);
        Assert.Equal("Hola Valentina, tu pedido salió. — Musa, arte en línea", texto);
    }

    private sealed class PasarelaEnMemoria : IPasarelaEmail
    {
        public List<(int ClienteId, string Texto)> Entregados { get; } = [];
        public void Enviar(int clienteId, string texto) => Entregados.Add((clienteId, texto));
    }

    private static string Capturar(Action accion)
    {
        var original = Console.Out;
        var buffer = new StringWriter();
        Console.SetOut(buffer);
        try { accion(); }
        finally { Console.SetOut(original); }
        return buffer.ToString();
    }
}

/// <summary>Las pruebas que redirigen la consola no corren en paralelo entre sí.</summary>
[CollectionDefinition(nameof(ConsolaCompartida), DisableParallelization = true)]
public class ConsolaCompartida;
