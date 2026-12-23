using Microsoft.Extensions.DependencyInjection;
using Musa.Catalogo.Contracts;
using Musa.Catalogo.Domain;
using Musa.Messaging;
using Musa.SharedKernel;

namespace Musa.Catalogo.Application;

/// Puerto: Application dice QUÉ necesita; Infrastructure decide CÓMO (D2: repositorio). Hay dos adaptadores:
/// EF Core sobre SQL Server (si hay cadena de conexión) y uno en memoria (si no la hay).
public interface IObraRepository
{
    Task<Obra?> ObtenerAsync(int productoId, CancellationToken ct);
    Task<IReadOnlyList<Obra>> PorCodigosAsync(IReadOnlyCollection<string> codigos, CancellationToken ct);
    void Agregar(Obra obra);

    /// <summary>Unidad de trabajo: guarda TODO lo agregado y modificado en una sola transacción.</summary>
    Task GuardarAsync(CancellationToken ct);

    /// <summary>Verificar y descontar en UN paso atómico por línea, todas o ninguna (ejercicios 72 y 95).</summary>
    Task<Result<IReadOnlyList<ObraReservada>>> ReservarAtomicoAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct);
    Task LiberarAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct);

    /// <summary>UPDATE … OUTPUT deleted.Precio, inserted.Precio (ejercicio 75): el antes y el después en una sola sentencia.</summary>
    Task<IReadOnlyList<CambioDePrecio>> SubirPreciosAsync(int categoriaId, decimal porcentaje, bool simular, CancellationToken ct);
}

public sealed record CambioDePrecio(int ProductoId, string Nombre, decimal PrecioAntes, decimal PrecioDespues);

/// La membrana se implementa en Application: traduce del ADN interno al DTO público.
internal sealed class CatalogoApi(IObraRepository obras, IBusEventos bus) : ICatalogoApi
{
    public async Task<Result<ObraEnVenta>> ObtenerObraAsync(int productoId, CancellationToken ct)
    {
        var obra = await obras.ObtenerAsync(productoId, ct);
        if (obra is null) return CatalogoErrores.NoEncontrada(productoId);
        if (!obra.Activa) return CatalogoErrores.NoDisponible(productoId);
        return new ObraEnVenta(obra.ProductoId, obra.Nombre, obra.Precio.Valor);
    }

    // ═══ FLUJO "CREAR PEDIDO" · PASO 4 · [MEMBRANA de Catálogo] la reserva atómica
    public async Task<Result<IReadOnlyList<ObraReservada>>> ReservarAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct)
    {
        if (lineas.Count == 0 || lineas.Any(l => l.Cantidad <= 0)) return CatalogoErrores.CantidadInvalida;
        var reservadas = await obras.ReservarAtomicoAsync(lineas, ct);
        if (!reservadas.EsExito) return reservadas;
        // Si una obra quedó en 0, la hormona StockAgotado avisa (Notificaciones pide reponer).
        foreach (var agotada in reservadas.Valor.Where(r => r.StockRestante == 0))
            await bus.PublicarAsync(new StockAgotado(agotada.ProductoId, agotada.Nombre), ct);
        return reservadas;
    }

    public Task LiberarAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct) => obras.LiberarAsync(lineas, ct);
}

/// <summary>Traduce señales INTRACELULARES (eventos de dominio de Obra) en HORMONAS que cruzan la membrana.</summary>
internal static class Hormonas
{
    public static async Task LiberarAsync(IBusEventos bus, Obra obra, CancellationToken ct)
    {
        foreach (var evento in obra.EventosDominio)
        {
            IEventoIntegracion? hormona = evento switch
            {
                PrecioCambiado e => new PrecioActualizado(e.Obra.ProductoId, e.Obra.Nombre, e.Anterior, e.Nuevo),
                StockAgotadoEnObra e => new StockAgotado(e.Obra.ProductoId, e.Obra.Nombre),
                _ => null,
            };
            if (hormona is not null) await bus.PublicarAsync(hormona, ct);
        }
        obra.LimpiarEventos();
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogoApplication(this IServiceCollection services) =>
        services.AddScoped<ICatalogoApi, CatalogoApi>()
                .AddScoped<CatalogarObraHandler>()
                .AddScoped<CambiarPrecioHandler>()
                .AddScoped<ReponerStockHandler>()
                .AddScoped<RetirarObraHandler>()
                .AddScoped<ReservarStockHandler>()
                .AddScoped<SubirPreciosHandler>()
                .AddScoped<ImportarCatalogoHandler>();
}
