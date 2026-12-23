namespace Musa.Demo.Escenas;

public sealed class E38_Puertos : IEscena
{
    public int Numero => 38;
    public string Titulo => "Los puertos viven del lado de quien los usa (R2)";
    public string Idea => "Una interfaz le pertenece a quien la NECESITA, no a quien la implementa. Si «dame los clientes» vive en la carpeta de la base de datos, el núcleo mira hacia la infraestructura aunque solo use interfaces.";
    public string Analogia => "Un receptor de membrana lo fabrica la célula que escucha, con la forma que ella necesita; la hormona que encaja puede venir de cualquier glándula.";
    public (string, string) Entrevista => (
        "Usas interfaces para tus repositorios. ¿Dónde las pones?",
        "Del lado de quien las consume (inversión de dependencias): en la capa de aplicación o en una carpeta de puertos, nunca junto "
        + "a la implementación de base de datos. Así la infraestructura depende del núcleo y no al revés, y una prueba de arquitectura "
        + "falla si el núcleo vuelve a referenciar la carpeta de datos.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · R2, aceptado desde el principio");
        Ui.Info("Las 9 interfaces (ILectorCatalogo, IRepositorioPedidos, IRegistroReservas…) vivían en Datos/, junto a sus implementaciones.");
        Ui.Info("Los servicios y receptores solo usaban interfaces (la caracterización lo confirmó), pero tenían «using Musa.Demo.Datos».");
        Ui.Nota("Funciona, pero la flecha apunta mal: para pedir algo, el núcleo tenía que mirar la carpeta de quien lo guarda.");

        Ui.Paso("Ahora");
        Ui.Ok("Puertos/   las 9 interfaces: lo que el núcleo le pide al mundo (namespace Musa.Demo.Puertos)");
        Ui.Ok("Datos/     solo implementaciones: memoria y SQL Server cumplen los puertos");
        Ui.Ok("Aplicación, Mensajería, Curación y Liquidaciones: ni un «using Musa.Demo.Datos»");
        Ui.Info("Program.cs y las escenas siguen conociendo Datos/: son la raíz de composición y la vitrina, eligen las implementaciones.");

        Ui.Paso("Vigilado (PuertosTests)");
        Ui.Ok("Los consumidores no referencian Datos/ (IL, como NucleoLimpioTests)");
        Ui.Ok("Datos/ no declara interfaces; cada puerto tiene al menos una implementación");
        Ui.Ok("Los puertos no conocen Datos/ ni Salida/");

        Ui.Paso("La forma del diff");
        Ui.Ok("Movido:     Datos/Contratos.cs → Puertos/Puertos.cs (git mv) y las otras 6 interfaces, con sus comentarios");
        Ui.Info("Ajustado:   «using» en 38 archivos; ningún cuerpo de método cambió");
        Ui.Ok("Sin tocar:  las implementaciones, los servicios, los receptores y la salida de las escenas 1–37");
        return Task.CompletedTask;
    }
}
