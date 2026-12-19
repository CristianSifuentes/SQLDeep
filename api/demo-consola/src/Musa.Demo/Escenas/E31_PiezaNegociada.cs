using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E31_PiezaNegociada : IEscena
{
    public int Numero => 31;
    public string Titulo => "Negociar una pieza única: aceptar es prometer, y no se promete lo que no se tiene";
    public string Idea => "Negociar no aparta la obra: sigue a la venta. Aceptar sí la aparta, y por eso primero se aparta y después se acepta. Si ya no está, no hay trato.";
    public string Analogia => "Dos señales compiten por el mismo receptor: la célula no responde a la que «casi» se unió. Primero la unión, después la respuesta.";
    public (string, string) Entrevista => (
        "En tu marketplace se puede hacer una oferta por una obra única. ¿Qué pasa si alguien la compra a precio de lista mientras negocian?",
        "Que gana quien la aparte primero, con la misma operación atómica de siempre. Negociar no bloquea la obra (sería regalarle "
        + "48 horas de exclusividad a cualquiera que ofrezca poco). Aceptar sí: el caso de uso aparta la obra ANTES de aceptar; si ya "
        + "no está, no acepta y la negociación sigue abierta. Si la célula no acepta, suelta la obra. El acuerdo y la reserva vencen "
        + "juntos: si no paga en 24 horas, vuelve a la venta.");

    // EJEMPLOS (no son datos de Musa): dos originales únicos.
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);
    private static readonly Variante Oleo = new(1007, 1, "PINT-001-ORIG", "Óleo Atardecer en los Andes",
        new Dictionary<string, string> { ["edición"] = "original" }, 1250m, 1, PorEjemplar: true);

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var ahora = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
        var reservas = new ReservasEnMemoria();
        var servicio = new ServicioPiezaNegociada(reservas, new AcuerdosEnMemoria());
        var aLista = new ServicioEjemplares(reservas, new RelojManual(ahora));
        var acuarela = Ejemplar.Unico(6001, Acuarela.VarianteId);
        var oleo = Ejemplar.Unico(6002, Oleo.VarianteId);

        Ui.Paso("Auditoría · lo que la escena 23 dejó escrito");
        Ui.Info("Negociacion no sabe si la obra sigue libre (y no debe: no es asunto suyo).");
        Ui.Info("Pedido.AgregarAcordado rechaza lo que se vende por ejemplar: el precio acordado y la reserva no se juntaban.");
        Ui.Nota("Dos salidas malas: bloquear la obra al abrir la negociación (48 h de exclusividad por una oferta baja) o no bloquearla nunca (aceptar algo ya vendido).");

        Ui.Paso("1 · Se negocia, y mientras tanto la obra sigue a la venta");
        var n = Negociar(41, 8, Acuarela, piso: 330m, ahora, (300m, 360m, 345m));
        Ui.Info($"Cliente 8 ofrece $300 → la galería contraoferta $360 → el cliente sube a $345 · negociación {n.Estado}, la acuarela sin apartar");

        Ui.Paso("2 · La galería acepta: primero se aparta, después se acepta");
        var r = servicio.AceptarYApartar(n, Parte.Vendedor, [acuarela], 941, ahora);
        var linea = r.Valor!.Lineas[0];
        Ui.Ok($"Pedido #941 · {linea.Descripcion} · {Ui.Dinero(new Dinero(linea.PrecioUnitario, r.Valor.Moneda))}");
        Ui.Ok($"Acuarela apartada para #941 hasta {(ahora + Negociacion.VigenciaDelAcuerdo):dd/MM HH:mm} (lo que dura el acuerdo) · negociación {n.Estado}");
        Ui.Mal($"Otro cliente la compra a precio de lista → {aLista.Apartar(Pedido.EnLinea(942, 6, DateTime.Now), Acuarela, [acuarela]).Error}");

        Ui.Paso("3 · Se vendió mientras negociaban");
        var n2 = Negociar(42, 7, Oleo, piso: 1100m, ahora, (1000m, 1200m, 1150m));
        Ui.Ok($"Cliente 6 compra el óleo a $1,250 → {(aLista.Apartar(Pedido.EnLinea(943, 6, DateTime.Now), Oleo, [oleo]).Exito ? "apartado" : "no")}");
        Ui.Mal($"La galería acepta la oferta de $1,150 del cliente 7 → {servicio.AceptarYApartar(n2, Parte.Vendedor, [oleo], 944, ahora).Error}");
        Ui.Info($"Negociación {n2.Estado}: no se prometió nada. La galería puede rechazarla o la deja vencer.");

        Ui.Paso("4 · La carrera: 100 compradores a precio de lista contra la aceptación, en el mismo instante");
        var reservas3 = new ReservasEnMemoria();
        var servicio3 = new ServicioPiezaNegociada(reservas3, new AcuerdosEnMemoria());
        var lista3 = new ServicioEjemplares(reservas3, new RelojManual(ahora));
        var unica = Ejemplar.Unico(6003, Acuarela.VarianteId);
        var n3 = Negociar(43, 8, Acuarela, piso: 330m, ahora, (300m, 360m, 345m));
        var compras = Enumerable.Range(1, 100).Select(i => Task.Run(() => lista3.Apartar(Pedido.EnLinea(10_000 + i, 6, DateTime.Now), Acuarela, [unica]).Exito, ct));
        var aceptar = Task.Run(() => servicio3.AceptarYApartar(n3, Parte.Vendedor, [unica], 945, ahora).Exito, ct);
        var resultados = await Task.WhenAll(compras.Append(aceptar));
        Ui.Ok($"{resultados.Count(x => x)} dueño · ganó {(resultados[^1] ? "la oferta aceptada" : "un comprador de lista")} · negociación {n3.Estado}");

        Ui.Paso("5 · Si no paga en 24 horas");
        var despues = ahora + Negociacion.VigenciaDelAcuerdo + TimeSpan.FromMinutes(1);
        Ui.Ok($"Reserva de #941 a las {despues:dd/MM HH:mm} → {(reservas.ApartadoPor(acuarela.EjemplarId, despues) is null ? "vencida: la acuarela vuelve a la venta" : "sigue")}");
        Ui.Nota("El acuerdo y la reserva vencen juntos: no queda un precio especial sobre una obra que ya no está apartada.");

        Ui.Paso("La forma del diff");
        Ui.Ok("Agregado:   Pedido.AgregarEjemplarAcordado, ServicioPiezaNegociada (apartar → aceptar → agregar), esta escena");
        Ui.Info("Ajustado:   el mensaje de AgregarAcordado para un ejemplar (ahora dice el camino) y 1 línea en Program.cs");
        Ui.Ok("Sin tocar:  Negociacion, la reserva, el registro de acuerdos y las escenas 1–30");

        Ui.Paso("La base");
        Ui.Info("Nada nuevo: Ejemplares.ReservaVence = el vencimiento del acuerdo; DetallePedidos lleva EjemplarID y NegociacionID a la vez.");
        Ui.Nota("G13 · ¿Aceptar una oferta aparta la obra? ¿Por cuánto tiempo? Provisional: sí, lo que dura el acuerdo (24 h).");
    }

    private static Negociacion Negociar(int id, int clienteId, Variante variante, decimal piso, DateTimeOffset ahora, (decimal Oferta, decimal Contra, decimal Final) pasos)
    {
        var n = Negociacion.Abrir(id, clienteId, variante, Dinero.EnBase(piso), ahora, TimeSpan.FromHours(48)).Valor!;
        n.Ofertar(Dinero.EnBase(pasos.Oferta), ahora);
        n.Contraofertar(Dinero.EnBase(pasos.Contra), ahora);
        n.Ofertar(Dinero.EnBase(pasos.Final), ahora);
        return n;
    }
}
