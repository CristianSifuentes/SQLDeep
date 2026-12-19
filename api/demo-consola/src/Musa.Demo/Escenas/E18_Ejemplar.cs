using System.Collections.Concurrent;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

public sealed class E18_Ejemplar(ServicioEjemplares servicio, Inventario inventario) : IEscena
{
    public int Numero => 18;
    public string Titulo => "Ejemplar y reserva: una obra única nunca se vende dos veces";
    public string Idea => "Un contador dice cuántas quedan; un ejemplar dice cuál. Y apartarlo tiene que ser atómico: entre muchos a la vez, gana uno.";
    public string Analogia => "Un receptor y una sola molécula: muchas hormonas compiten, pero el sitio de unión admite una. Las demás siguen de largo.";
    public (string, string) Entrevista => (
        "Dos personas compran la misma obra única en el mismo segundo. ¿Cómo evitas venderla dos veces?",
        "No con un if que lee y luego escribe: entre la lectura y la escritura entra el otro. La reserva es una operación atómica "
        + "(compare-and-set en memoria; en SQL, UPDATE condicional con @@ROWCOUNT = 1 o un índice UNIQUE). Vence si el carrito se "
        + "abandona, se confirma al vender y, si el pedido la rechaza, se libera. Y lo pruebo con cientos de compradores concurrentes.");

    // Ejemplos (no son datos de Musa): una acuarela original única y una foto en edición de 5, firmada.
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);
    private static readonly Variante Foto = new(1005, 15, "FOTO-001-ED5", "Fotografía Salar de Uyuni",
        new Dictionary<string, string> { ["edición"] = "numerada de 5, firmada" }, 599.99m, 5, PorEjemplar: true);

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · hoy todo se cuenta con un número");
        Ui.Info($"Inventario: la acuarela (variante 2) tiene stock {await inventario.StockDeAsync(2, ct)}. ¿Cuál de las {await inventario.StockDeAsync(2, ct)} se lleva el cliente? El número no lo sabe.");
        Ui.Nota("Para un bloc de acuarela da igual cuál. Para una foto firmada 3/5 o un original, NO: cada unidad es una obra distinta.");

        Ui.Paso("Ejemplares (EJEMPLO, no datos de Musa)");
        var edicion = Ejemplar.Edicion(5101, Foto.VarianteId, 5);
        var unica = Ejemplar.Unico(5001, Acuarela.VarianteId);
        Ui.Info($"{Foto.Descripcion}: {string.Join(", ", edicion.Select(e => e.Numeracion))}");
        Ui.Info($"{Acuarela.Descripcion}: {unica.Numeracion}");

        Ui.Paso("La membrana del Pedido");
        var p = new Pedido(909, 8, 4, 4, DateTime.Now);
        Ui.Mal($"AgregarLinea(foto, 1)        → {p.AgregarLinea(Foto, 1).Error}");
        p.AgregarEjemplar(Foto, edicion[2]);
        Ui.Ok($"AgregarEjemplar(foto, 3/5)   → {p.Lineas[0].Descripcion}");
        Ui.Mal($"AgregarEjemplar(foto, 3/5)   → {p.AgregarEjemplar(Foto, edicion[2]).Error}");
        Ui.Nota("El pedido sabe que no tiene la 3/5 dos veces. Que NADIE MÁS la tenga no lo puede saber él: eso es la reserva.");

        Ui.Paso("La carrera: 200 compradores en el mismo instante por la acuarela única");
        var ingenua = await Carrera(new ServicioEjemplares(new ReservasIngenuas(), TimeProvider.System), Acuarela, [unica]);
        Ui.Mal($"Reserva ingenua (lee, luego escribe):  {ingenua} ganadores{(ingenua == 1 ? " (esta vez tuvo suerte; vuelve a correrla)" : ": la misma obra vendida varias veces")}");
        Ui.Ok($"Reserva atómica (compare-and-set):     {await Carrera(servicio, Acuarela, [unica])} ganador");
        Ui.Ok($"Edición de 5, 200 compradores:          {await Carrera(new ServicioEjemplares(new ReservasEnMemoria(), TimeProvider.System), Foto, edicion)} ganadores, cada uno con un ejemplar distinto");

        Ui.Paso("El carrito abandonado: la reserva vence a los 15 minutos");
        var reloj = new RelojManual(DateTimeOffset.UtcNow);
        var conReloj = new ServicioEjemplares(new ReservasEnMemoria(), reloj);
        var ana = new Pedido(910, 8, 4, 4, DateTime.Now);
        var beto = new Pedido(911, 2, 4, 4, DateTime.Now);
        Ui.Ok($"12:00  pedido #910 aparta la acuarela        → {(conReloj.Apartar(ana, Acuarela, [unica]).Exito ? "apartada" : "no")}");
        reloj.Avanzar(TimeSpan.FromMinutes(14));
        Ui.Mal($"12:14  pedido #911 la intenta                → {conReloj.Apartar(beto, Acuarela, [unica]).Error}");
        reloj.Avanzar(TimeSpan.FromMinutes(2));
        Ui.Ok($"12:16  pedido #911 la intenta de nuevo       → {(conReloj.Apartar(beto, Acuarela, [unica]).Exito ? "apartada: la de #910 venció" : "no")}");
        Ui.Ok($"       #911 confirma la venta               → {(conReloj.ConfirmarVenta(beto) ? "vendida: ya no vence" : "no")}");
        Ui.Nota("El tiempo se simula con un TimeProvider inyectado: «pasaron 16 minutos» tarda un instante, en la escena y en las pruebas.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Ejemplar, Pedido.AgregarEjemplar, IRegistroReservas + ReservasEnMemoria, ServicioEjemplares, RelojManual, esta escena");
        Ui.Info("Ajustado:   Variante.PorEjemplar y DetallePedido.EjemplarId (opcionales, al final), AgregarLinea rechaza lo que se vende por ejemplar, 2 líneas en Program.cs");
        Ui.Ok("Sin tocar:  ServicioPedidos, Inventario, descuentos, envío, el bus y las escenas 1–17: lo de siempre sigue siendo fungible");

        Ui.Paso("La base (expandir) y la atomicidad en SQL");
        Ui.Info("1. Ejemplares (EjemplarID, VarianteID, Numeracion, PedidoID NULL, ReservaVence NULL) y DetallePedidos.EjemplarID NULL");
        Ui.Info("2. Apartar = UPDATE Ejemplares SET PedidoID = @p, ReservaVence = @v WHERE EjemplarID = @e AND (PedidoID IS NULL OR ReservaVence < @ahora)");
        Ui.Info("   y gana solo quien obtiene @@ROWCOUNT = 1. Nunca «SELECT para ver si está libre» y luego «UPDATE».");
        Ui.Nota("Esta es la misma idea que R3: quien asigna lo único (un id, un ejemplar) es la operación atómica, no un if previo.");
    }

    private static async Task<int> Carrera(ServicioEjemplares servicio, Variante variante, IReadOnlyList<Ejemplar> ejemplares)
    {
        var compradores = Enumerable.Range(1, 200).Select(i => new Pedido(10_000 + i, 8, 4, 4, DateTime.Now));
        var resultados = await Task.WhenAll(compradores.Select(p => Task.Run(() => servicio.Apartar(p, variante, ejemplares))));
        return resultados.Count(r => r.Exito);
    }

    /// <summary>✗ Anti-ejemplo: revisar y LUEGO escribir. Entre las dos cosas entra otro comprador. Nunca se registra en DI.</summary>
    private sealed class ReservasIngenuas : IRegistroReservas
    {
        private readonly ConcurrentDictionary<int, int> _apartados = new();

        public bool IntentarReservar(int ejemplarId, int pedidoId, DateTimeOffset vence, DateTimeOffset ahora)
        {
            if (_apartados.ContainsKey(ejemplarId)) return false; // "está libre", leído...
            Thread.Sleep(1);                                       // ...el tiempo que tarda un viaje a la base...
            _apartados[ejemplarId] = pedidoId;                     // ...y escrito, aunque otro ya lo hizo
            return true;
        }

        public bool Confirmar(int ejemplarId, int pedidoId) => true;
        public void Liberar(int ejemplarId, int pedidoId) => _apartados.TryRemove(ejemplarId, out _);
        public int? ApartadoPor(int ejemplarId, DateTimeOffset ahora) => _apartados.TryGetValue(ejemplarId, out var p) ? p : null;
    }
}
