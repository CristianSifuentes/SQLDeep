using Microsoft.EntityFrameworkCore;
using Musa.Catalogo.Application;
using Musa.Catalogo.Contracts;
using Musa.Catalogo.Domain;
using Musa.SharedKernel;

namespace Musa.Catalogo.Infrastructure;

/// <summary>El adaptador real: EF Core sobre SQL Server.</summary>
internal sealed class ObraRepositoryEf(CatalogoDbContext db) : IObraRepository
{
    public async Task<Obra?> ObtenerAsync(int productoId, CancellationToken ct) => await db.Obras.FindAsync([productoId], ct);

    // codigos.Contains(o.Codigo): la lista viaja como UN parámetro JSON y SQL Server la abre con OPENJSON (EF 8+).
    public async Task<IReadOnlyList<Obra>> PorCodigosAsync(IReadOnlyCollection<string> codigos, CancellationToken ct) =>
        await db.Obras.Where(o => codigos.Contains(o.Codigo)).ToListAsync(ct);

    public void Agregar(Obra obra) => db.Obras.Add(obra);

    public Task GuardarAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    /// <summary>
    /// La reserva SIN SOBREVENTA (ejercicios 72 y 95). La versión incorrecta lee el stock y después resta: entre las dos
    /// sentencias otra sesión puede vender la misma unidad. Aquí cada línea es UN UPDATE con la condición en el WHERE:
    ///     UPDATE Productos SET Stock = Stock - @n WHERE ProductoID = @id AND Activo = 1 AND Stock >= @n
    /// SQL Server toma un bloqueo de actualización sobre la fila y evalúa la condición de forma atómica. Si afecta 0 filas,
    /// no alcanzó: ROLLBACK de todas las líneas anteriores (todo o nada).
    /// </summary>
    public Task<Result<IReadOnlyList<ObraReservada>>> ReservarAtomicoAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct) =>
        // Con reintentos automáticos (EnableRetryOnFailure), una transacción propia DEBE ir dentro de la estrategia de
        // ejecución: si hay una falla transitoria, se reintenta el bloque ENTERO, no una sentencia suelta a mitad de camino.
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var reservadas = new List<ObraReservada>(lineas.Count);
            // Siempre en el MISMO orden (por ProductoID): dos pedidos con las mismas obras piden los bloqueos en el mismo
            // orden y no pueden quedar esperándose uno al otro (deadlock).
            foreach (var linea in lineas.OrderBy(l => l.ProductoId))
            {
                var afectadas = await db.Obras
                    .Where(o => o.ProductoId == linea.ProductoId && o.Activa && o.Stock >= linea.Cantidad)
                    .ExecuteUpdateAsync(s => s.SetProperty(o => o.Stock, o => o.Stock - linea.Cantidad), ct);
                if (afectadas == 0)
                {
                    await tx.RollbackAsync(ct);
                    return await DiagnosticarAsync(linea, ct);
                }
                var obra = await db.Obras.AsNoTracking().Where(o => o.ProductoId == linea.ProductoId)
                                         .Select(o => new { o.Nombre, o.Precio, o.Stock }).SingleAsync(ct);
                reservadas.Add(new ObraReservada(linea.ProductoId, obra.Nombre, obra.Precio.Valor, linea.Cantidad, obra.Stock));
            }
            await tx.CommitAsync(ct);
            return Result<IReadOnlyList<ObraReservada>>.De(reservadas);
        });

    /// <summary>¿Por qué no se pudo? El ADN lo explica con la misma regla (PuedeReservar), ya fuera de la transacción.</summary>
    private async Task<Result<IReadOnlyList<ObraReservada>>> DiagnosticarAsync(LineaAReservar linea, CancellationToken ct)
    {
        var obra = await db.Obras.AsNoTracking().SingleOrDefaultAsync(o => o.ProductoId == linea.ProductoId, ct);
        if (obra is null) return CatalogoErrores.NoEncontrada(linea.ProductoId);
        var regla = obra.PuedeReservar(linea.Cantidad);
        return regla.Error ?? CatalogoErrores.StockInsuficiente(linea.ProductoId, linea.Cantidad, obra.Stock);
    }

    public async Task LiberarAsync(IReadOnlyList<LineaAReservar> lineas, CancellationToken ct)
    {
        foreach (var linea in lineas.OrderBy(l => l.ProductoId))
            await db.Obras.Where(o => o.ProductoId == linea.ProductoId)
                          .ExecuteUpdateAsync(s => s.SetProperty(o => o.Stock, o => o.Stock + linea.Cantidad), ct);
    }

    /// <summary>
    /// ExecuteUpdate devuelve solo CUÁNTAS filas cambió. Para el antes y el después en la MISMA sentencia hace falta
    /// OUTPUT, que EF no genera: SQL a mano, parametrizado ({categoriaId} y {porcentaje} viajan como @p0 y @p1).
    /// El factor se calcula en SQL (100 + %) / 100: un parámetro DECIMAL(18,2) con 1.055 se redondearía a 1.06.
    /// </summary>
    public async Task<IReadOnlyList<CambioDePrecio>> SubirPreciosAsync(int categoriaId, decimal porcentaje, bool simular, CancellationToken ct) =>
        simular
            ? await db.Database.SqlQuery<CambioDePrecio>($"""
                SELECT ProductoID AS ProductoId, NombreProducto AS Nombre, Precio AS PrecioAntes,
                       CAST(Precio * (100 + {porcentaje}) / 100 AS DECIMAL(10,2)) AS PrecioDespues
                FROM Productos WHERE CategoriaID = {categoriaId}
                """).ToListAsync(ct)
            : await db.Database.SqlQuery<CambioDePrecio>($"""
                UPDATE Productos SET Precio = CAST(Precio * (100 + {porcentaje}) / 100 AS DECIMAL(10,2))
                OUTPUT inserted.ProductoID AS ProductoId, inserted.NombreProducto AS Nombre,
                       deleted.Precio AS PrecioAntes, inserted.Precio AS PrecioDespues
                WHERE CategoriaID = {categoriaId}
                """).ToListAsync(ct);
}
