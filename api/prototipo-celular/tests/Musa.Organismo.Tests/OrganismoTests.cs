using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace Musa.Organismo.Tests;

/// <summary>El organismo ENTERO (Program.cs real) contra la base Musa del contenedor. Sin MUSA_CONN, se saltan.</summary>
public sealed class OrganismoFixture : IDisposable
{
    public WebApplicationFactory<Program> Fabrica { get; } = new();
    public HttpClient Http { get; }

    public OrganismoFixture() => Http = Fabrica.CreateClient();

    public void Dispose()
    {
        Http.Dispose();
        Fabrica.Dispose();
    }
}

public sealed class FactConMusaAttribute : FactAttribute
{
    public FactConMusaAttribute() { if (Base.Cadena is null) Skip = "Define MUSA_CONN (docker compose up) para probar el organismo contra la base."; }
}

/// <summary>Acceso directo a la base para PREPARAR y LIMPIAR (las pruebas dejan la base como la encontraron).</summary>
internal static class Base
{
    public static string? Cadena => Environment.GetEnvironmentVariable("MUSA_CONN");

    public static async Task<T> EscalarAsync<T>(string sql)
    {
        await using var c = new SqlConnection(Cadena);
        await c.OpenAsync();
        await using var cmd = new SqlCommand(sql, c);
        return (T)Convert.ChangeType((await cmd.ExecuteScalarAsync())!, typeof(T));
    }

    public static async Task EjecutarAsync(string sql)
    {
        await using var c = new SqlConnection(Cadena);
        await c.OpenAsync();
        await using var cmd = new SqlCommand(sql, c);
        await cmd.ExecuteNonQueryAsync();
    }

    public static Task<int> StockAsync(int productoId) => EscalarAsync<int>($"SELECT Stock FROM Productos WHERE ProductoID = {productoId}");

    /// <summary>IDENTITY no retrocede solo: tras borrar las filas de prueba, se vuelve a poner en el máximo que queda.</summary>
    public static Task ResembrarAsync(string tabla, string columna) =>
        EjecutarAsync($"DECLARE @m INT = (SELECT ISNULL(MAX({columna}), 0) FROM {tabla}); DBCC CHECKIDENT ('{tabla}', RESEED, @m) WITH NO_INFOMSGS;");

    public static async Task BorrarPedidoAsync(int pedidoId)
    {
        await EjecutarAsync($"DELETE FROM DetallePedidos WHERE PedidoID = {pedidoId}; DELETE FROM Pedidos WHERE PedidoID = {pedidoId};");
        await ResembrarAsync("Pedidos", "PedidoID");
        await ResembrarAsync("DetallePedidos", "DetalleID");
    }
}

public sealed class OrganismoTests(OrganismoFixture organismo) : IClassFixture<OrganismoFixture>
{
    private readonly HttpClient _http = organismo.Http;

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    // ═══ Ribosoma + sistema inmune ═══

    [FactConMusa]
    public async Task El_ribosoma_sintetiza_el_CRUD_completo_y_el_sistema_inmune_traduce_la_base()
    {
        await Base.EjecutarAsync("DELETE FROM Paises WHERE CodigoPais = 'ZQ'");
        try
        {
            var alta = await _http.PostAsJsonAsync("/api/organizacion/paises", new { codigoPais = "ZQ", nombrePais = "Zuqueria", continente = "América" });
            Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
            var id = (await JsonAsync(alta)).GetProperty("paisId").GetInt32();

            var duplicado = await _http.PostAsJsonAsync("/api/organizacion/paises", new { codigoPais = "ZQ", nombrePais = "Otra", continente = "América" });
            Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);
            Assert.Equal("Base.Duplicado", (await JsonAsync(duplicado)).GetProperty("title").GetString());

            var invalido = await _http.PostAsJsonAsync("/api/organizacion/paises", new { codigoPais = "z1", nombrePais = "", continente = "América" });
            Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
            var errores = (await JsonAsync(invalido)).GetProperty("errors");
            Assert.True(errores.TryGetProperty("codigoPais", out _) && errores.TryGetProperty("nombrePais", out _));

            var cambio = await _http.PutAsJsonAsync($"/api/organizacion/paises/{id}", new { codigoPais = "ZQ", nombrePais = "Zuqueria del Sur", continente = "América" });
            Assert.Equal("Zuqueria del Sur", (await JsonAsync(cambio)).GetProperty("nombrePais").GetString());

            Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/organizacion/paises/{id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/organizacion/paises/{id}")).StatusCode);

            var enUso = await _http.DeleteAsync("/api/organizacion/paises/1");   // Argentina tiene sucursales y clientes
            Assert.Equal(HttpStatusCode.Conflict, enUso.StatusCode);
            Assert.Equal("Base.EnUso", (await JsonAsync(enUso)).GetProperty("title").GetString());
        }
        finally
        {
            await Base.EjecutarAsync("DELETE FROM Paises WHERE CodigoPais = 'ZQ'");
            await Base.ResembrarAsync("Paises", "PaisID");
        }
    }

    [FactConMusa]
    public async Task El_keyset_recorre_todo_sin_repetir_ni_saltear_aunque_el_orden_tenga_empates()
    {
        // Apellido tiene MUCHOS empates (40 combinaciones repetidas): el desempate por la clave es lo que hace correcto al cursor.
        var esperado = new List<int>();
        await using (var c = new SqlConnection(Base.Cadena))
        {
            await c.OpenAsync();
            await using var cmd = new SqlCommand("SELECT ClienteID FROM Clientes ORDER BY Apellido DESC, ClienteID DESC", c);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) esperado.Add(r.GetInt32(0));
        }

        var recorrido = new List<int>();
        string? cursor = null;
        do
        {
            var url = "/api/clientes/clientes?orden=-apellido&tamano=7" + (cursor is null ? "" : "&cursor=" + cursor);
            var pagina = await JsonAsync(await _http.GetAsync(url));
            recorrido.AddRange(pagina.GetProperty("filas").EnumerateArray().Select(f => f.GetProperty("clienteId").GetInt32()));
            cursor = pagina.GetProperty("siguiente").GetString();
        } while (cursor is not null);

        Assert.Equal(esperado, recorrido);
    }

    [FactConMusa]
    public async Task Ordenar_por_una_columna_no_ordenable_es_un_400_claro()
    {
        var r = await _http.GetAsync("/api/catalogo/obras?orden=precio");   // Precio es un value object con conversión
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("Ribosoma.OrdenInvalido", (await JsonAsync(r)).GetProperty("title").GetString());
    }

    // ═══ La saga del pedido: reserva atómica, compensación y máquina de estados ═══

    [FactConMusa]
    public async Task Crear_y_cancelar_un_pedido_descuenta_y_devuelve_el_stock()
    {
        var (antes21, antes23) = (await Base.StockAsync(21), await Base.StockAsync(23));
        var r = await _http.PostAsJsonAsync("/api/pedidos", new { clienteId = 7, sucursalId = 8, empleadoId = 8, lineas = new[] { new { productoId = 21, cantidad = 2 }, new { productoId = 23, cantidad = 3 } } });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var pedido = await JsonAsync(r);
        var id = pedido.GetProperty("pedidoId").GetInt32();
        try
        {
            Assert.Equal("En proceso", pedido.GetProperty("estado").GetString());
            Assert.Equal((antes21 - 2, antes23 - 3), (await Base.StockAsync(21), await Base.StockAsync(23)));
            // El total que guardó el ADN coincide con el detalle (la consulta del ejercicio 77 no lo detecta).
            Assert.Equal(0, await Base.EscalarAsync<int>($"SELECT COUNT(*) FROM Pedidos p WHERE p.PedidoID = {id} AND p.Total <> (SELECT SUM(Cantidad * PrecioUnitario) FROM DetallePedidos WHERE PedidoID = {id})"));

            Assert.Equal(HttpStatusCode.OK, (await _http.PostAsync($"/api/pedidos/{id}/enviar", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await _http.PostAsync($"/api/pedidos/{id}/enviar", null)).StatusCode);   // ya enviado
            var cancelado = await JsonAsync(await _http.PostAsync($"/api/pedidos/{id}/cancelar", null));
            Assert.Equal("Cancelado", cancelado.GetProperty("estado").GetString());
            Assert.Equal((antes21, antes23), (await Base.StockAsync(21), await Base.StockAsync(23)));                    // compensado
        }
        finally
        {
            await Base.BorrarPedidoAsync(id);
            await Base.EjecutarAsync($"UPDATE Productos SET Stock = {antes21} WHERE ProductoID = 21; UPDATE Productos SET Stock = {antes23} WHERE ProductoID = 23;");
        }
    }

    [FactConMusa]
    public async Task Si_una_linea_no_alcanza_no_se_reserva_ninguna_y_no_nace_el_pedido()
    {
        var (antes21, pedidos) = (await Base.StockAsync(21), await Base.EscalarAsync<int>("SELECT COUNT(*) FROM Pedidos"));
        var r = await _http.PostAsJsonAsync("/api/pedidos", new { clienteId = 7, sucursalId = 8, empleadoId = 8, lineas = new[] { new { productoId = 21, cantidad = 1 }, new { productoId = 14, cantidad = 99_999 } } });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal("Obra.StockInsuficiente", (await JsonAsync(r)).GetProperty("title").GetString());
        Assert.Equal(antes21, await Base.StockAsync(21));                                       // ROLLBACK de la línea 21
        Assert.Equal(pedidos, await Base.EscalarAsync<int>("SELECT COUNT(*) FROM Pedidos"));
    }

    [FactConMusa]
    public async Task Si_la_base_rechaza_el_pedido_la_saga_compensa_el_stock()
    {
        var antes = await Base.StockAsync(21);
        var r = await _http.PostAsJsonAsync("/api/pedidos", new { clienteId = 99_999, sucursalId = 8, empleadoId = 8, lineas = new[] { new { productoId = 21, cantidad = 1 } } });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal("Base.ReferenciaInexistente", (await JsonAsync(r)).GetProperty("title").GetString());   // la FK de Clientes
        Assert.Equal(antes, await Base.StockAsync(21));                                                      // la compensación corrió
    }

    [FactConMusa]
    public async Task Veinte_compradores_a_la_vez_nunca_compran_mas_de_lo_que_hay()
    {
        var alta = await _http.PostAsJsonAsync("/api/catalogo/obras", new { codigo = "TEST-95", nombre = "Última unidad (prueba)", categoriaId = 1, precio = 10m, stock = 5 });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var id = (await JsonAsync(alta)).GetProperty("productoId").GetInt32();
        try
        {
            // 20 peticiones HTTP SIMULTÁNEAS: cada una con su scope, su DbContext y su conexión.
            var respuestas = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
                _http.PostAsJsonAsync($"/api/catalogo/obras/{id}/reservar", new { cantidad = 1 })));
            Assert.Equal(5, respuestas.Count(x => x.StatusCode == HttpStatusCode.OK));
            Assert.Equal(15, respuestas.Count(x => x.StatusCode == HttpStatusCode.Conflict));
            Assert.Equal(0, await Base.StockAsync(id));                                          // ni -1 ni -15
        }
        finally
        {
            await Base.EjecutarAsync($"DELETE FROM Productos WHERE ProductoID = {id}");
            await Base.ResembrarAsync("Productos", "ProductoID");
        }
    }

    // ═══ Mantenimiento, Dynabook, hormonas ═══

    [FactConMusa]
    public async Task Purgar_en_simulacro_cuenta_pero_no_borra()
    {
        var antes = await Base.EscalarAsync<int>("SELECT COUNT(*) FROM Pedidos");
        var r = await JsonAsync(await _http.PostAsync("/api/ventas/mantenimiento/purgar-cancelados?simular=true", null));
        Assert.True(r.GetProperty("pedidosBorrados").GetInt32() > 0);
        Assert.Equal(antes - r.GetProperty("pedidosBorrados").GetInt32(), r.GetProperty("pedidosRestantes").GetInt32());
        Assert.Equal(antes, await Base.EscalarAsync<int>("SELECT COUNT(*) FROM Pedidos"));        // ROLLBACK
    }

    [FactConMusa]
    public async Task El_Dynabook_muestra_el_SQL_que_salio_de_verdad()
    {
        var d = await JsonAsync(await _http.GetAsync("/api/consultas/ejercicios/43"));
        Assert.Equal("Hibrida", d.GetProperty("estrategia").GetString());
        Assert.Contains("GROUP BY", d.GetProperty("sqlEjecutado")[0].GetProperty("sql").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await _http.GetAsync("/api/consultas/ejercicios/95")).StatusCode);   // escribe
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/consultas/reporte-mensual/2024/13")).StatusCode);
    }

    [FactConMusa]
    public async Task Cambiar_un_precio_libera_una_hormona_que_la_auditoria_anota()
    {
        var antes = await Base.EscalarAsync<decimal>("SELECT Precio FROM Productos WHERE ProductoID = 22");
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await _http.PutAsJsonAsync("/api/catalogo/obras/22/precio", new { precio = antes + 1 })).StatusCode);
            // La hormona viaja en OTRO hilo: se espera un poco a que el distribuidor la entregue.
            for (var i = 0; i < 40; i++)
            {
                var auditoria = await JsonAsync(await _http.GetAsync("/api/notificaciones/auditoria-precios"));
                if (auditoria.EnumerateArray().Any(e => e.GetProperty("productoId").GetInt32() == 22 && e.GetProperty("precioNuevo").GetDecimal() == antes + 1)) return;
                await Task.Delay(50);
            }
            Assert.Fail("La auditoría no recibió la hormona PrecioActualizado.");
        }
        finally
        {
            await Base.EjecutarAsync($"UPDATE Productos SET Precio = {antes.ToString(System.Globalization.CultureInfo.InvariantCulture)} WHERE ProductoID = 22");
        }
    }

    [FactConMusa]
    public async Task Los_signos_vitales_leen_la_carga_del_sistema_por_PInvoke()
    {
        var s = await JsonAsync(await _http.GetAsync("/api/organismo/signos-vitales"));
        Assert.True(s.GetProperty("comandosSql").GetInt64() >= 0);
        if (!OperatingSystem.IsWindows()) Assert.Equal(3, s.GetProperty("cargaPromedio").GetArrayLength());
    }
}
