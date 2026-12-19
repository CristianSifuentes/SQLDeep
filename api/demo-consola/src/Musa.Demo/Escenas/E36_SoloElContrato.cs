namespace Musa.Demo.Escenas;

public sealed class E36_SoloElContrato : IEscena
{
    public int Numero => 36;
    public string Titulo => "Notificaciones depende solo del contrato: lo que se comparte es el lenguaje, no el código";
    public string Idea => "Dos procesos que comparten código se despliegan juntos aunque vivan separados. Lo que deben compartir es el contrato (las hormonas) y, si acaso, una plataforma sin reglas de negocio.";
    public string Analogia => "Dos organismos que se comunican por feromonas no comparten órganos: comparten la forma de la molécula. Cada uno la fabrica y la lee con su propio cuerpo.";
    public (string, string) Entrevista => (
        "Sacaste un servicio de tu monolito, pero sigue referenciando el proyecto del monolito. ¿Qué problema tiene?",
        "Que no es independiente: cualquier cambio en el monolito lo obliga a recompilar y redesplegar, y puede usar sin querer clases "
        + "que no son suyas. Separo un proyecto de contratos (los eventos y su formato), que no depende de nada, y una plataforma sin "
        + "dominio (transporte, idempotencia). El servicio tiene su propio modelo y sus propios datos de referencia, y una prueba de "
        + "arquitectura falla si alguien vuelve a referenciar el monolito.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · lo que dejó escrito la escena 32");
        Ui.Mal("Musa.Notificaciones → Musa.Demo: el proyecto entero (dominio, datos, escenas) para reusar UNA clase");
        Ui.Nota("Separados en procesos, pero no en despliegues: cambiar una escena del demo obligaba a recompilar Notificaciones.");

        Ui.Paso("Los proyectos ahora");
        Ui.Ok("Musa.Contratos    las hormonas, Dinero y ContratoHormonas (+ grabaciones v0/v1)   → no depende de nada de Musa");
        Ui.Ok("Musa.Plataforma   el bus (memoria y RabbitMQ), reintentos, bandejas de entrada, consola → solo del contrato");
        Ui.Ok("Musa.Notificaciones                                                          → solo contrato + plataforma");
        Ui.Info("Musa.Demo                                                                    → contrato + plataforma (como cualquier proceso)");
        Ui.Nota("Dinero vive en el contrato a propósito: es vocabulario compartido (shared kernel). El dominio puede usarlo; la plataforma, no al revés.");

        Ui.Paso("Lo que Notificaciones tuvo que hacer suyo");
        Ui.Ok("Destinatario (id y nombre): SU modelo del cliente, no el Cliente del catálogo con sus 6 campos");
        Ui.Ok("DirectorioEnMemoria: su copia de los datos de referencia (los 9 clientes reales: id y nombre)");
        Ui.Ok("AvisosDePedido: su receptor; mismo texto y misma FallaPermanente que la célula del demo");
        Ui.Mal("Hoy hay DOS receptores que avisan: el del demo (en proceso) y el de Notificaciones. Está escrito, no escondido:");
        Ui.Info("cuando Notificaciones sea el único que avisa, el demo borra el suyo (estrangulamiento). Y su directorio se alimentaría");
        Ui.Info("de eventos (ClienteRegistrado) o de la base de clientes: nunca de una referencia al código de otro proceso.");

        Ui.Paso("Vigilado (IntegracionTests/DependenciasEntreProcesosTests, sin Docker)");
        Ui.Ok("Musa.Contratos no referencia ningún proyecto de Musa");
        Ui.Ok("Musa.Plataforma referencia solo Musa.Contratos");
        Ui.Ok("Musa.Notificaciones referencia solo Musa.Contratos y Musa.Plataforma");
        Ui.Ok("NucleoLimpioTests: el dominio tampoco puede ver Musa.Plataforma ni RabbitMQ");
        Ui.Info("Y las pruebas de procesos (escenas 32 y 35) pasan igual con el Notificaciones nuevo: misma salida, otra dependencia.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Musa.Contratos, Musa.Plataforma, el modelo propio de Notificaciones, DependenciasEntreProcesosTests, esta escena");
        Ui.Info("Movido:     hormonas, Dinero, ContratoHormonas y grabaciones → Contratos; bus, bandejas, reintentos y Ui → Plataforma (con git mv)");
        Ui.Ok("Sin tocar:  la lógica de cada clase movida, los receptores del demo y la salida de las escenas 1–35");
        return Task.CompletedTask;
    }
}
