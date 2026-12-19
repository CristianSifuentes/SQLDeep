using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Caracterización de los avisos (escenas 2, 3 y 8): el texto exacto que ve el cliente y el contador heredado.
/// Se escribió ANTES de sacar la consola del dominio (R1). Después del cambio, estas expectativas no deben moverse.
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
            new NotificadorEmail().Notificar(Valentina, "tu certificado de autenticidad está listo");
            new NotificadorWhatsApp().Notificar(Valentina, "tu certificado de autenticidad está listo");
        });

        Assert.Contains("📧 [Email] cliente 94: Hola Valentina, tu certificado de autenticidad está listo. — Musa, arte en línea", salida);
        Assert.Contains("📱 [WhatsApp] cliente 94: Hola Valentina, tu certificado de autenticidad está listo. — Musa, arte en línea", salida);
    }

    [Fact]
    public void Cada_canal_lleva_su_propio_contador()
    {
        var email = new NotificadorEmail();
        Capturar(() => { email.Notificar(Valentina, "uno"); email.Notificar(Valentina, "dos"); });

        Assert.Equal(2, email.Enviados);
        Assert.Equal(0, new NotificadorWhatsApp().Enviados);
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
