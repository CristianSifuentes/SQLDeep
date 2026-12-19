using Musa.Demo.Dominio;

namespace Musa.Demo.Escenas;

public sealed class E39_Capacidades(CotizadorEnvio cotizador) : IEscena
{
    public int Numero => 39;
    public string Titulo => "El envío pregunta «¿es frágil?», no «¿es la categoría 1, 2 o 5?» (R6)";
    public string Idea => "Una regla que decide por ids de categoría crece con la taxonomía y se rompe en silencio. Una regla que pregunta por una capacidad no cambia: cambia el dato de quién la tiene.";
    public string Analogia => "Una enzima reconoce un enlace químico, no el nombre de la molécula. Cualquier molécula nueva con ese enlace la activa sin que la enzima cambie.";
    public (string, string) Entrevista => (
        "Tu regla de envío dice «si la categoría es 1, 2 o 5, cobra embalaje frágil». ¿Qué le cambias?",
        "La hago preguntar por una capacidad («¿es frágil?») y pongo qué categorías la tienen en datos de referencia, en un solo lugar "
        + "con nombre (y mañana, en una tabla). Así, una categoría nueva no exige tocar la regla, y una prueba lo demuestra: con el "
        + "dato vacío la regla deja de reconocer los ids, y una categoría inventada se vuelve frágil agregando una fila.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · R6");
        Ui.Info("EmbalajeFragil:          Fragiles = [1, 2, 5]   // Pintura, Escultura, Cerámica");
        Ui.Info("CertificadoAutenticidad: Originales = [1, 2, 3] // Pintura, Escultura, Fotografía");
        Ui.Nota("Dos reglas con números mágicos que se repiten. Una categoría nueva «Vitrales» no pagaría embalaje hasta que alguien edite el código.");

        Ui.Paso("Ahora: la regla pregunta por la capacidad; el dato dice quién la tiene");
        Ui.Ok("EmbalajeFragil.Aplica(c)          => c.Tiene(Capacidad.Fragil)");
        Ui.Ok("CertificadoAutenticidad.Aplica(c) => c.Tiene(Capacidad.Original)");
        Ui.Info("CapacidadesPorCategoria.DeHoy: 1 y 2 → frágil + original · 3 → original · 5 → frágil (los mismos datos, en UN lugar)");
        Ui.Info("El cotizador agrega las capacidades al contexto; una regla sin ellas lanza (error de programación).");

        Ui.Paso("Lo de siempre no se movió");
        var chile = new Pais(2, "CL", "Chile", "América del Sur");
        foreach (var (id, nombre) in new[] { (1, "Pintura"), (3, "Fotografía"), (5, "Cerámica"), (6, "Libros de Arte") })
        {
            var cargos = cotizador.Cotizar(new ContextoEnvio(new Producto(99, "X", nombre, id, 100m, 1), chile, chile)).Select(c => c.Cargo);
            Ui.Info($"{nombre,-15} → {string.Join(" · ", cargos)}");
        }
        Ui.Nota("CapacidadesTests caracterizó las 8 categorías antes del cambio: ninguna cambió de cargos.");

        Ui.Paso("Lo que ahora es un dato (EJEMPLO: 99 Vitrales)");
        var conVitrales = new CapacidadesPorCategoria(new Dictionary<int, IReadOnlySet<string>> { [99] = new HashSet<string> { Capacidad.Fragil } });
        var vitral = new CotizadorEnvio([new EnvioBase(), new EmbalajeFragil(), new CertificadoAutenticidad()], conVitrales)
            .Cotizar(new ContextoEnvio(new Producto(99, "VIT-001", "Vitral", 99, 300m, 1), chile, chile));
        Ui.Ok($"Vitral → {string.Join(" · ", vitral.Select(c => $"{c.Cargo} {Ui.Dinero(c.Monto)}"))}: sin tocar una regla");
        Ui.Info("En SQL: CategoriaCapacidades (CategoriaID, Capacidad); cargarla es un adaptador que construye CapacidadesPorCategoria.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Capacidad, CapacidadesPorCategoria (con los datos de hoy), ContextoEnvio.Tiene, CapacidadesTests, esta escena");
        Ui.Info("Ajustado:   EmbalajeFragil y CertificadoAutenticidad (una línea cada una); CotizadorEnvio agrega capacidades (parámetro opcional)");
        Ui.Ok("Sin tocar:  los montos, los otros cargos, quién construye el cotizador y la salida de las escenas 1–38");
        return Task.CompletedTask;
    }
}
