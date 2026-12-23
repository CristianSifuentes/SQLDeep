using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E19_Creador(ILectorCatalogo catalogo, ILectorCreadores lectorCreadores) : IEscena
{
    public int Numero => 19;
    public string Titulo => "Creador: quién hizo cada cosa, sin inventarlo";
    public string Idea => "El autor no es parte del nombre del producto: es una relación con un rol. Y lo que no se sabe, se deja sin registrar.";
    public string Analogia => "Un gen puede expresarse en varios tejidos con funciones distintas: la misma persona es autora en un libro y artista en otro.";
    public (string, string) Entrevista => (
        "¿Dónde pones el rol: en la persona o en la relación?",
        "En la relación. Si el rol vive en la persona, Frida Kahlo tiene que elegir entre autora y artista de su propio diario. "
        + "Con una tabla de autorías (producto, creador, rol) un producto puede tener varios creadores y una persona varios roles. "
        + "Y no extraigo autores de los nombres con una regex: en «Botero - Obra Completa» Botero es el tema, no el autor.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var productos = await catalogo.ProductosAsync(ct);
        var creadores = (await lectorCreadores.CreadoresAsync(ct)).ToDictionary(c => c.CreadorId);
        var autorias = await lectorCreadores.AutoriasAsync(ct);

        Ui.Paso("Auditoría · los autores viven dentro del NOMBRE (filas reales de Musa)");
        Ui.Info("#29 La Historia del Arte - Gombrich    → después del guion: el autor");
        Ui.Info("#31 Modos de Ver - John Berger         → después del guion: el autor");
        Ui.Info("#32 Botero - Obra Completa             → ANTES del guion, y Botero no es el autor: es el TEMA del libro");
        Ui.Info("#30 El Diario de Frida Kahlo           → sin guion: la autora va dentro del título");
        Ui.Mal("Regla ingenua «lo que va después del guion es el autor» → registraría a «Obra Completa» como autor");
        Ui.Nota("Por eso las autorías se cargan como DATOS revisados, no se extraen con una regex. Y las obras de arte no dicen quién las pintó.");

        Ui.Paso("Decisiones provisionales (escritas, con revisión pendiente con el cliente)");
        Ui.Info("G2 · Autor, artista, marca y editorial son el mismo concepto: Creador. El ROL vive en la autoría, no en la persona");
        Ui.Info("G1 · La identidad será una Cuenta con roles; un Creador NO es una Cuenta (Gombrich nunca tendrá una)");
        Ui.Info("G8 · ¿«Trata sobre» (Botero en su monografía) es una relación del catálogo? Abierta: no se carga");

        Ui.Paso($"Quién creó cada producto ({productos.Count} en el catálogo)");
        foreach (var p in productos)
        {
            var de = Autorias.De(p.ProductoId, autorias, creadores);
            var texto = de.Count == 0 ? "— sin registrar (no se inventa)" : string.Join(" · ", de.Select(d => $"{d.Creador.Nombre} ({d.Rol})"));
            if (de.Count == 0) Ui.Info($"#{p.ProductoId,-3} {p.NombreProducto,-34} {texto}");
            else Ui.Ok($"#{p.ProductoId,-3} {p.NombreProducto,-34} {texto}");
        }
        Ui.Nota("Con MUSA_CONN (39 productos) aparecen también Gombrich (#29) y Frida Kahlo, autora Y artista de su diario (#30).");

        Ui.Paso("Tres conceptos que no se deben fundir");
        Ui.Info("Creador   quien hizo la obra        Frida Kahlo, una marca, una editorial     catálogo");
        Ui.Info("Vendedor  quien la vende (esc. 17)  Musa, una galería                         comercio");
        Ui.Info("Cuenta    quien entra al sistema    un cliente, un artista vivo (G1)           identidad");
        Ui.Nota("Puente con la red social: un artista vivo, con su Cuenta, «reclama» su Creador. Eso es después; el Creador ya existe sin cuenta.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Creador, RolCreador, Autoria, Autorias.De, ILectorCreadores, CreadoresEnMemoria, esta escena");
        Ui.Info("Ajustado:   1 línea en Program.cs");
        Ui.Ok("Sin tocar:  Producto, Pedido, Variante y todo lo demás: la autoría es una relación nueva, no una columna en Productos");

        Ui.Paso("La base, en dos despliegues (expandir y contraer)");
        Ui.Info("1. Creadores (CreadorID, Nombre) y Autorias (ProductoID, CreadorID, Rol), con PK (ProductoID, CreadorID, Rol)");
        Ui.Info("2. Cargar las autorías revisadas a mano, no con un UPDATE que parta los nombres por el guion");
        Ui.Info("3. Contraer: «Modos de Ver - John Berger» pasa a llamarse «Modos de Ver»; el autor ya vive en Autorias");
    }
}
