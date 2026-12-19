using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E13_Organigrama(ILectorCatalogo catalogo, ILectorOrganigrama organigrama,
                                    ServicioPedidos pedidos, IBusDeEventos bus) : IEscena
{
    public int Numero => 13;
    public string Titulo => "Organigrama: jefes, empleados y recursividad";
    public string Idea => "Un árbol es un nodo más sus subárboles: una función que se llama a sí misma lo recorre sin saber cuántos niveles tiene.";
    public string Analogia => "Linaje celular: cada célula solo sabe cuál es su madre; el tejido completo aparece al preguntar \"¿y tus hijas?\" una y otra vez.";
    public (string, string) Entrevista => (
        "¿Cuándo usas recursión y cuándo un ciclo?",
        "Recursión cuando la estructura es recursiva (un árbol: cada subárbol es un árbol). Un ciclo cuando es una cadena "
        + "(subir a los jefes es una línea). Siempre con caso base y guardia de ciclos: en .NET un StackOverflow no se puede "
        + "atrapar y tumba el proceso; en SQL la CTE recursiva se corta con MAXRECURSION (100 por defecto).");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var empleadosTarea = catalogo.EmpleadosAsync(ct);
        var nuevosTarea = organigrama.PuestosNuevosAsync(ct);
        var relacionesTarea = organigrama.RelacionesAsync(ct);
        await Task.WhenAll(empleadosTarea, nuevosTarea, relacionesTarea);
        var empleados = empleadosTarea.Result.Concat(nuevosTarea.Result).ToList();
        var relaciones = relacionesTarea.Result;

        Ui.Paso("Descubrimiento: el dato que falta");
        Ui.Info("Musa no tiene jerarquías: ninguna tabla se apunta a sí misma. Propuesta: Empleados.JefeID → Empleados.EmpleadoID.");
        Ui.Info($"Por sucursal hay 2 empleados (1 nivel). Para que haya árbol se arma REGIONAL: AR + CL + EC, {relaciones.Count} filas.");
        foreach (var n in nuevosTarea.Result)
            Ui.Info($"Puesto nuevo (no existe en Musa): #{n.EmpleadoId} {n.Nombre} {n.Apellido} · {n.Cargo}");

        Ui.Paso("Auditoría: mismo nombre, distinto EmpleadoID");
        var enArbol = relaciones.Select(r => r.EmpleadoId).ToHashSet();
        foreach (var g in empleados.Where(e => enArbol.Contains(e.EmpleadoId))
                     .GroupBy(e => $"{e.Nombre} {e.Apellido}").Where(g => g.Count() > 1))
            Ui.Info($"{g.Key,-16} {string.Join(" · ", g.Select(e => $"#{e.EmpleadoId} {e.Cargo}"))}");
        Ui.Nota("¿Misma persona con dos puestos o error de carga? Lo decide el negocio. Por eso el árbol usa IDs, nunca nombres.");

        var r = Organigrama.Crear(empleados, relaciones);
        if (!r.Exito) { Ui.Mal(r.Error!); return; }
        var arbol = r.Valor!;

        Ui.Paso("Recursión 1 · dibujar el árbol (no sabe cuántos niveles hay)");
        foreach (var raiz in arbol.Raices)
        {
            Ui.Info(Etiqueta(raiz));
            Dibujar(arbol, raiz.EmpleadoId, "");
        }

        Ui.Paso("Recursión 2 · descendientes y niveles de María López #2");
        foreach (var (e, nivel) in arbol.Recorrer(2).Skip(1))
            Ui.Info($"nivel +{nivel}  {Etiqueta(e)}");
        Ui.Ok($"{arbol.Descendientes(2).Count()} personas reportan (directa o indirectamente) a María #2");

        Ui.Paso("Hacia arriba no hace falta recursión: un while que sube por los jefes");
        foreach (var id in new[] { 22, 18, 5 })
            Ui.Info($"#{id,-3} {arbol.Ruta(id)}");

        Ui.Paso("Recursión 3 · ventas por rama: lo propio + lo de cada subárbol");
        SolicitudPedido[] solicitudes =
        [
            new(94, 3, 23, [(1, 1)]),   // Valentina (VIP) compra en Córdoba, la atiende Juan #23
            new(16, 2, 22, [(22, 3)]),  // Jimena compra en Palermo, la atiende María #22
            new(21, 4, 4, [(3, 1)]),    // Antonio, Santiago Centro, Ana #4
            new(2, 5, 5, [(12, 2)]),    // Florencia, Providencia, Luis #5
            new(42, 18, 18, [(24, 1)]), // Renata, Guayaquil, Lucía #18
        ];
        var creados = new List<Pedido>();
        foreach (var s in solicitudes)
        {
            var p = await pedidos.CrearAsync(s, ct);
            if (p.Exito) creados.Add(p.Valor!); else Ui.Mal(p.Error!);
        }
        await bus.EsperarInactivoAsync(ct);

        var propias = creados.GroupBy(p => p.EmpleadoId).ToDictionary(g => g.Key, g => g.Sum(p => p.Total));
        decimal PropioDe(int id) => propias.GetValueOrDefault(id);

        foreach (var id in new[] { OrganigramaEnMemoria.DireccionRegional, 1, 2, 3, 25, 37 })
        {
            var e = arbol[id];
            Ui.Info($"{Etiqueta(e),-52} propio {Ui.Dinero(PropioDe(id)),10}   rama {Ui.Dinero(arbol.SumarRama(id, PropioDe)),10}");
        }
        var totalRaiz = arbol.SumarRama(OrganigramaEnMemoria.DireccionRegional, PropioDe);
        if (totalRaiz == creados.Sum(p => p.Total))
            Ui.Ok($"La rama de la raíz suma {Ui.Dinero(totalRaiz)} = total de los {creados.Count} pedidos: nada se pierde ni se cuenta dos veces");
        Ui.Nota("Solo cuentan los pedidos de esta escena. Los gerentes no venden directo, pero su rama sí.");

        Ui.Paso("Datos sucios: alguien carga un ciclo");
        var conCiclo = relaciones.Select(x => x.EmpleadoId == OrganigramaEnMemoria.DireccionRegional ? x with { JefeId = 22 } : x);
        var malo = Organigrama.Crear(empleados, conCiclo);
        Ui.Mal($"Rechazado. {malo.Error}");
        var propio = Organigrama.Crear(empleados, relaciones.Append(new RelacionJefe(4, 4)));
        Ui.Mal($"Rechazado. {propio.Error}");
        Ui.Nota("Sin esta guardia, Recorrer() no termina: StackOverflowException, que en .NET NO se puede atrapar.");
        Ui.Nota("La célula valida al nacer; por eso los recorridos recursivos pueden confiar en que terminan.");

        Ui.Paso("Puente a SQL: las mismas piezas en una CTE recursiva");
        Ui.Info("Caso base (la raíz, JefeId null)         ↔  miembro ANCLA (WHERE JefeID IS NULL)");
        Ui.Info("Llamada a Subordinados(id)               ↔  miembro RECURSIVO (UNION ALL + JOIN por JefeID)");
        Ui.Info("Parámetro nivel + 1                      ↔  columna Nivel + 1");
        Ui.Info("Guardia de ciclos                        ↔  OPTION (MAXRECURSION n)");
        Ui.Nota("Escribir la CTE completa queda como práctica en SQLDeep (pide agregar JefeID con un script aparte).");

        Ui.Paso("¿Cuánto código costó?");
        Ui.Ok("Agregado:   RelacionJefe, Organigrama, ILectorOrganigrama, OrganigramaEnMemoria, esta escena");
        Ui.Info("Ajustado:   CatalogoEnMemoria (+7 empleados reales de Musa), Program.cs (1 registro)");
        Ui.Ok("Sin tocar:  Empleado, Pedido, ServicioPedidos, bus, analítica y las escenas 1–12");
        Ui.Nota("JefeId no entró al record Empleado: el organigrama es otra pregunta (cohesión). En la base sí sería una columna.");
    }

    // RECURSIÓN de presentación: el prefijo crece por nivel ("│  " si quedan hermanos, "   " si no).
    private static void Dibujar(Organigrama arbol, int jefeId, string prefijo)
    {
        var hijos = arbol.Subordinados(jefeId).ToList();
        for (var i = 0; i < hijos.Count; i++)
        {
            var ultimo = i == hijos.Count - 1;
            Ui.Info($"{prefijo}{(ultimo ? "└─ " : "├─ ")}{Etiqueta(hijos[i])}");
            Dibujar(arbol, hijos[i].EmpleadoId, prefijo + (ultimo ? "   " : "│  "));
        }
    }

    private static string Etiqueta(Empleado e) => $"{e.Nombre} {e.Apellido} #{e.EmpleadoId} · {e.Cargo}";
}
