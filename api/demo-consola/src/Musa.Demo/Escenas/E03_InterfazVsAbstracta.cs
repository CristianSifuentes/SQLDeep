using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E03_InterfazVsAbstracta(ILectorCatalogo catalogo, IEnumerable<IReglaDescuento> reglas,
                                            IEnumerable<Notificador> canales) : IEscena
{
    public int Numero => 3;
    public string Titulo => "Abstracción: interfaz vs clase abstracta";
    public string Idea => "Interfaz = 'qué sabes hacer'. Clase abstracta = 'qué somos y qué código compartimos'.";
    public string Analogia => "Interfaz = receptor de membrana (cualquier célula lo puede tener). Abstracta = linaje celular con ADN común.";
    public (string, string) Entrevista => (
        "¿Cuándo usarías una clase abstracta en vez de una interfaz?",
        "Cuando las implementaciones comparten código o estado y son 'del mismo tipo' (Template Method). "
        + "Si solo necesito un contrato, o una clase debe cumplir varios, uso interfaz. Por defecto: interfaz.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Interfaz IReglaDescuento: solo contrato, cero código compartido");
        foreach (var r in reglas)
            Ui.Info($"{r.GetType().Name,-22} implementa IReglaDescuento → {r.Descripcion}");

        Ui.Paso("Clase abstracta Notificador: el esqueleto Notificar() es común; Enviar() varía");
        var cliente = (await catalogo.ClientesAsync(ct)).First(c => c.ClienteId == 94);
        foreach (var canal in canales)
            canal.Notificar(cliente, "tu certificado de autenticidad está listo");
        foreach (var canal in canales)
            Ui.Info($"{canal.Canal,-9} lleva {canal.Enviados} envíos (estado compartido heredado)");

        Ui.Paso("Resumen");
        Ui.Info("                 Interfaz              Clase abstracta");
        Ui.Info("Estado (campos)  no                    sí");
        Ui.Info("Código común     no (salvo default)    sí (Template Method)");
        Ui.Info("Herencia         varias por clase      solo una");
        Ui.Info("Úsala para       capacidades           familias con esqueleto común");
    }
}
