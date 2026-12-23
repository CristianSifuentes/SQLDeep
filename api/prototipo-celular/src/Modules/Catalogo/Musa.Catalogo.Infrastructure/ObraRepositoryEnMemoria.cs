using Musa.Catalogo.Application;
using Musa.Catalogo.Contracts;
using Musa.Catalogo.Domain;
using Musa.SharedKernel;

namespace Musa.Catalogo.Infrastructure;

/// <summary>
/// Adaptador en memoria: el organismo funciona aunque no haya base (sin MUSA_CONN). Mismas reglas, otro «cómo»:
/// la atomicidad que en SQL da el UPDATE … WHERE Stock >= @n, aquí la da un lock (una sola reserva a la vez).
/// </summary>
internal sealed class ObraRepositoryEnMemoria : IObraRepository
{
    private readonly Lock _cerrojo = new();      // System.Threading.Lock (.NET 9): un lock dedicado, más liviano que lock(object)
    private readonly Dictionary<int, Obra> _obras = Sembrar();
    private int _ultimoId = 39;

    public Task<Obra?> ObtenerAsync(int productoId, CancellationToken ct)
    {
        lock (_cerrojo) return Task.FromResult(_obras.GetValueOrDefault(productoId));
    }

    public Task<IReadOnlyList<Obra>> PorCodigosAsync(IReadOnlyCollection<string> codigos, CancellationToken ct)
    {
        lock (_cerrojo) return Task.FromResult<IReadOnlyList<Obra>>([.. _obras.Values.Where(o => codigos.Contains(o.Codigo))]);
    }

    public void Agregar(Obra obra)
    {
        lock (_cerrojo) _obras.Add(obra.ConId(++_ultimoId).ProductoId, obra);
    }

    public Task GuardarAsync(CancellationToken ct) => Task.CompletedTask;   // en memoria, ya está «guardado»

    public Task<Result<IReadOnlyList<ObraReservada>>> ReservarAtomicoAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct)
    {
        lock (_cerrojo)
        {
            // Primero se VERIFICA todo; recién después se descuenta: todo o nada sin necesidad de deshacer.
            foreach (var l in lineas)
            {
                if (!_obras.TryGetValue(l.ProductoId, out var obra)) return Task.FromResult<Result<IReadOnlyList<ObraReservada>>>(CatalogoErrores.NoEncontrada(l.ProductoId));
                var puede = obra.PuedeReservar(l.Cantidad);
                if (!puede.EsExito) return Task.FromResult<Result<IReadOnlyList<ObraReservada>>>(puede.Error!);
            }
            var reservadas = lineas.Select(l =>
            {
                var obra = _obras[l.ProductoId];
                obra.Reservar(l.Cantidad);
                obra.LimpiarEventos();
                return new ObraReservada(obra.ProductoId, obra.Nombre, obra.Precio.Valor, l.Cantidad, obra.Stock);
            }).ToList();
            return Task.FromResult(Result<IReadOnlyList<ObraReservada>>.De(reservadas));
        }
    }

    public Task LiberarAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct)
    {
        lock (_cerrojo)
            foreach (var l in lineas)
                if (_obras.TryGetValue(l.ProductoId, out var obra)) obra.Reponer(l.Cantidad);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CambioDePrecio>> SubirPreciosAsync(int categoriaId, decimal porcentaje, bool simular, CancellationToken ct)
    {
        lock (_cerrojo)
        {
            var cambios = new List<CambioDePrecio>();
            foreach (var obra in _obras.Values.Where(o => o.CategoriaId == categoriaId))
            {
                var antes = obra.Precio.Valor;
                var despues = Math.Round(antes * (100 + porcentaje) / 100, 2, MidpointRounding.AwayFromZero);
                if (!simular) { obra.CambiarPrecio(despues); obra.LimpiarEventos(); }
                cambios.Add(new CambioDePrecio(obra.ProductoId, obra.Nombre, antes, despues));
            }
            return Task.FromResult<IReadOnlyList<CambioDePrecio>>(cambios);
        }
    }

    private static Dictionary<int, Obra> Sembrar()
    {
        // Mismos IDs, códigos y precios que la base Musa.
        var obras = new[]
        {
            Obra.Crear("PINT-001", "Óleo Atardecer en los Andes", 1, 2299.99m, 3).Valor.ConId(1),
            Obra.Crear("MAT-001", "Óleos Profesionales 6 Colores", 4, 14.99m, 63).Valor.ConId(21),
            Obra.Crear("LIB-001", "La Historia del Arte - Gombrich", 6, 42.99m, 25).Valor.ConId(29),
        }.ToDictionary(o => o.ProductoId);
        obras[29].Retirar();   // para probar "ya no está a la venta"
        return obras;
    }
}
