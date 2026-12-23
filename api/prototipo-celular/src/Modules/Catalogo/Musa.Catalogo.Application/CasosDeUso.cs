using Musa.Catalogo.Contracts;
using Musa.Catalogo.Domain;
using Musa.Messaging;
using Musa.SharedKernel;

namespace Musa.Catalogo.Application;

// Cada caso de uso = un mensaje (comando) + su handler. Un handler orquesta; las REGLAS están en Obra.

public sealed record CatalogarObraCommand(string Codigo, string Nombre, int CategoriaId, decimal Precio, int Stock, string? Descripcion = null);
public sealed record ObraCatalogadaDto(int ProductoId, string Codigo, string Nombre, decimal Precio, int Stock);

public sealed class CatalogarObraHandler(IObraRepository obras, IBusEventos bus)
{
    public async Task<Result<ObraCatalogadaDto>> ManejarAsync(CatalogarObraCommand cmd, CancellationToken ct)
    {
        var obra = Obra.Crear(cmd.Codigo, cmd.Nombre, cmd.CategoriaId, cmd.Precio, cmd.Stock, cmd.Descripcion);
        if (!obra.EsExito) return obra.Error!;
        obras.Agregar(obra.Valor);
        await obras.GuardarAsync(ct);   // código duplicado o categoría inexistente → la base lo rechaza → sistema inmune (409)
        await bus.PublicarAsync(new ObraCatalogada(obra.Valor.ProductoId, obra.Valor.Codigo, obra.Valor.Nombre), ct);
        return new ObraCatalogadaDto(obra.Valor.ProductoId, obra.Valor.Codigo, obra.Valor.Nombre, obra.Valor.Precio.Valor, obra.Valor.Stock);
    }
}

public sealed class CambiarPrecioHandler(IObraRepository obras, IBusEventos bus)
{
    public async Task<Result<CambioDePrecio>> ManejarAsync(int productoId, decimal nuevo, CancellationToken ct)
    {
        if (await obras.ObtenerAsync(productoId, ct) is not { } obra) return CatalogoErrores.NoEncontrada(productoId);
        var antes = obra.Precio.Valor;
        var cambio = obra.CambiarPrecio(nuevo);
        if (!cambio.EsExito) return cambio.Error!;
        await obras.GuardarAsync(ct);
        await Hormonas.LiberarAsync(bus, obra, ct);   // PrecioCambiado (dominio) → PrecioActualizado (hormona): la auditoría del ej. 74
        return new CambioDePrecio(obra.ProductoId, obra.Nombre, antes, obra.Precio.Valor);
    }
}

public sealed record ObraEnStock(int ProductoId, string Nombre, int Stock, bool Activa);

public sealed class ReponerStockHandler(IObraRepository obras)
{
    public async Task<Result<ObraEnStock>> ManejarAsync(int productoId, int cantidad, CancellationToken ct)
    {
        if (await obras.ObtenerAsync(productoId, ct) is not { } obra) return CatalogoErrores.NoEncontrada(productoId);
        var r = obra.Reponer(cantidad);
        if (!r.EsExito) return r.Error!;
        await obras.GuardarAsync(ct);
        return new ObraEnStock(obra.ProductoId, obra.Nombre, obra.Stock, obra.Activa);
    }
}

public sealed class RetirarObraHandler(IObraRepository obras)
{
    public async Task<Result<ObraEnStock>> ManejarAsync(int productoId, bool retirar, CancellationToken ct)
    {
        if (await obras.ObtenerAsync(productoId, ct) is not { } obra) return CatalogoErrores.NoEncontrada(productoId);
        if (retirar) obra.Retirar(); else obra.Reactivar();
        await obras.GuardarAsync(ct);
        return new ObraEnStock(obra.ProductoId, obra.Nombre, obra.Stock, obra.Activa);
    }
}

/// <summary>Ejercicio 95: reservar unidades sueltas (dos cajeros, la última unidad). La membrana hace el trabajo atómico.</summary>
public sealed class ReservarStockHandler(ICatalogoApi catalogo)
{
    public async Task<Result<ObraReservada>> ManejarAsync(int productoId, int cantidad, CancellationToken ct)
    {
        var r = await catalogo.ReservarAsync([new LineaAReservar(productoId, cantidad)], ct);
        return r.EsExito ? r.Valor[0] : r.Error!;
    }
}

/// <summary>Ejercicio 75: subir un % los precios de una categoría y devolver el antes y el después.</summary>
public sealed class SubirPreciosHandler(IObraRepository obras, IBusEventos bus)
{
    public async Task<Result<IReadOnlyList<CambioDePrecio>>> ManejarAsync(int categoriaId, decimal porcentaje, bool simular, CancellationToken ct)
    {
        if (porcentaje is <= -100 or > 1000)
            return Error.Validacion("Precios.PorcentajeInvalido", "El porcentaje debe estar entre -100 (exclusivo) y 1000.");
        var cambios = await obras.SubirPreciosAsync(categoriaId, porcentaje, simular, ct);
        if (!simular)
            foreach (var c in cambios.Where(c => c.PrecioAntes != c.PrecioDespues))
                await bus.PublicarAsync(new PrecioActualizado(c.ProductoId, c.Nombre, c.PrecioAntes, c.PrecioDespues), ct);
        return Result<IReadOnlyList<CambioDePrecio>>.De(cambios);
    }
}
