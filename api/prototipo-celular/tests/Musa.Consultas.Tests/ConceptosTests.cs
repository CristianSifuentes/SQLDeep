using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application;
using Musa.Consultas.Application.Conceptos;
using Musa.Consultas.Application.Modelo;
using Musa.Consultas.Infrastructure;

namespace Musa.Consultas.Tests;

/// <summary>Los cinco bloques de LINQ avanzado, demostrados: cada prueba muestra el comportamiento y lo fija.</summary>
public sealed class ConceptosTests
{
    private static IMusaLectura Base() => ConsultasModule.Crear(BaseMusa.Cadena!);

    // ═══ 1 · Diferida, inmediata y streaming ═══

    [FactConMusa]
    public async Task Diferida_usa_el_valor_de_la_variable_al_ejecutar_no_al_declarar()
    {
        var (consulta, cambiarMinimo) = Ejecucion.ProductosDesde(Base(), 500m);
        var congelada = await consulta.ToListAsync();     // INMEDIATA: se ejecuta aquí con 500 → 5 productos

        cambiarMinimo(2000m);                              // la variable capturada cambia…
        var otraVez = await consulta.ToListAsync();        // …y la MISMA consulta ahora trae otra cosa

        Assert.Equal(5, congelada.Count);
        Assert.Single(otraVez);                            // solo el óleo de $2,299.99
        Assert.Equal(5, congelada.Count);                  // la lista materializada no cambió
    }

    [Fact]
    public void Where_entrega_en_streaming_y_OrderBy_lee_todo_antes()
    {
        var streaming = Ejecucion.OrdenDeEjecucion([3, 1, 2], ordenar: false);
        var buffer = Ejecucion.OrdenDeEjecucion([3, 1, 2], ordenar: true);

        Assert.Equal(["leo 3", "entrego 3", "leo 1", "entrego 1"], streaming);  // intercalado; el 2 ni se lee
        Assert.Equal(["leo 3", "leo 1", "leo 2", "entrego 1", "entrego 2"], buffer); // lee los 3 antes de entregar
    }

    // ═══ 2 · IEnumerable vs. IQueryable ═══

    [FactConMusa]
    public void IQueryable_manda_el_filtro_a_SQL_y_AsEnumerable_lo_deja_en_memoria()
    {
        var db = Base();
        var enSql = Proveedores.CarosEnSql(db).ToQueryString();
        var sinFiltro = db.Productos.ToQueryString();       // lo que viaja cuando el Where queda después de AsEnumerable

        Assert.Contains("WHERE [p].[Precio] > 500", enSql);
        Assert.DoesNotContain("WHERE", sinFiltro);
        Assert.Equal(Proveedores.CarosEnSql(db).Count(), Proveedores.CarosEnMemoria(db).Count()); // mismo resultado, otro costo
    }

    [FactConMusa]
    public void Un_metodo_propio_dentro_de_un_IQueryable_no_se_traduce_y_lanza()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Proveedores.CarosConMetodoPropio(Base()).ToList());
        Assert.Contains("could not be translated", error.Message);
    }

    [FactConMusa]
    public void Una_Expression_reutilizable_si_se_traduce()
    {
        var sql = Base().Productos.Where(Proveedores.Caro).ToQueryString();
        Assert.Contains("WHERE [p].[Precio] > 500", sql);
    }

    [FactConMusa]
    public void Ordenar_por_un_record_construido_no_se_traduce_y_ordenar_antes_si()
    {
        var db = Base();
        Assert.Throws<InvalidOperationException>(() => Proveedores.OrdenadoPorRecord(db).ToList());
        Assert.Equal(39, Proveedores.OrdenadoAntesDeProyectar(db).ToList().Count);
    }

    // ═══ 3 · Composición ═══

    [FactConMusa]
    public async Task GroupJoin_con_DefaultIfEmpty_es_un_LEFT_JOIN()
    {
        var consulta = Composicion.PaisesConSucursales(Base());
        var paises = await consulta.ToListAsync();

        Assert.Contains("LEFT JOIN", consulta.ToQueryString());
        Assert.Equal(12, paises.Count);                                   // los 12 países, tengan o no sucursales
        Assert.Equal(20, paises.Sum(p => p.Sucursales));                  // las 20 sucursales, repartidas
    }

    [FactConMusa]
    public async Task SelectMany_aplana_pedidos_en_lineas()
    {
        var top = await Composicion.MasVendidos(Base(), 3).ToListAsync();
        Assert.Equal(3, top.Count);
        Assert.True(top[0].Unidades >= top[1].Unidades && top[1].Unidades >= top[2].Unidades);
    }

    [Fact]
    public void Aggregate_con_semilla_calcula_varios_acumulados_en_una_pasada()
    {
        var resumen = Composicion.Resumir([("Óleo Atardecer", 1, 2299.99m), ("Bloc de Acuarela", 3, 22.99m)]);
        Assert.Equal(new ResumenPedido(2, 4, 2368.96m, "Óleo Atardecer"), resumen);
    }

    [Fact]
    public void Chunk_arma_lotes_y_el_ultimo_puede_ser_mas_chico()
    {
        var lotes = Composicion.EnLotes([.. Enumerable.Range(1, 60).Select(i => $"cliente{i}@musa.test")], 25).ToList();
        Assert.Equal([25, 25, 10], lotes.Select(l => l.Length));
    }

    [Fact]
    public void Un_comparador_propio_junta_ciudades_escritas_distinto()
    {
        string[] ciudades = ["Bogotá", "bogota ", "BOGOTÁ", "Medellín"];
        Assert.Equal(4, ciudades.Distinct().Count());                              // sin comparador: 4 «ciudades»
        Assert.Equal(2, ciudades.Distinct(CiudadNormalizada.Instancia).Count());   // con comparador: 2
    }

    [FactConMusa]
    public async Task MaxBy_y_MinBy_devuelven_el_elemento_entero()
    {
        var db = Base();
        var (_, masCaro, masBarato) = Composicion.Extremos(await db.Clientes.ToListAsync(), await db.Productos.ToListAsync());
        Assert.Equal("Óleo Atardecer en los Andes", masCaro.NombreProducto);
        Assert.Equal(12.99m, masBarato.Precio);
    }

    // ═══ 4 · Dinámicas ═══

    [FactConMusa]
    public void Solo_viajan_los_filtros_que_llegaron()
    {
        var db = Base();
        var sinFiltros = Dinamicas.Aplicar(db.Productos, new FiltroProductos()).ToQueryString();
        var conDos = Dinamicas.Aplicar(db.Productos, new FiltroProductos(CategoriaId: 1, PrecioMaximo: 500)).ToQueryString();

        Assert.DoesNotContain("WHERE", sinFiltros);
        Assert.Contains("[p].[CategoriaID] = @", conDos);
        Assert.Contains("[p].[Precio] <= @", conDos);
        Assert.DoesNotContain("LIKE", conDos);              // el texto no llegó: no hay LIKE
    }

    [FactConMusa]
    public async Task La_busqueda_pagina_en_la_base()
    {
        var pagina = await Dinamicas.BuscarAsync(Base(), new FiltroProductos(PrecioMinimo: 50, PrecioMaximo: 150, Pagina: 2, Tamano: 10), default);
        Assert.Equal(15, pagina.Total);                     // los 15 del ejercicio 11
        Assert.Equal(2, pagina.Paginas);
        Assert.Equal(5, pagina.Filas.Count);                // la página 2 trae los 5 restantes
    }

    [FactConMusa]
    public void Dos_Expression_se_combinan_con_O_sin_perder_la_traduccion()
    {
        var caroODeFotografia = Proveedores.Caro.O(p => p.CategoriaId == 3);
        var db = Base();
        var sql = db.Productos.Where(caroODeFotografia).ToQueryString();

        Assert.Contains("OR", sql);
        Assert.Equal(db.Productos.Count(p => p.Precio > 500 || p.CategoriaId == 3), db.Productos.Count(caroODeFotografia));
    }

    // ═══ 5 · Rendimiento ═══

    [Fact]
    public void PLINQ_da_lo_mismo_que_secuencial_y_AsOrdered_conserva_el_orden()
    {
        decimal[] totales = [.. Enumerable.Range(1, 400).Select(i => i * 13.37m)];
        var reloj = Stopwatch.StartNew();
        var secuencial = Rendimiento.PuntajesSecuencial(totales);
        var tSecuencial = reloj.Elapsed;
        reloj.Restart();
        var paralelo = Rendimiento.PuntajesEnParalelo(totales);
        var tParalelo = reloj.Elapsed;

        Assert.Equal(secuencial, paralelo);                 // mismo resultado y mismo orden
        // Con más de un núcleo debería ganar; no se exige para que la prueba no dependa de la máquina.
        Assert.True(tParalelo > TimeSpan.Zero && tSecuencial > TimeSpan.Zero);
    }

    [Fact]
    public void Un_operador_con_yield_acumula_en_streaming()
    {
        decimal[] ventas = [100m, 250.5m, 49.5m];
        var conAcumulado = ventas.ConAcumulado(v => v).Select(x => x.Acumulado);
        Assert.Equal([100m, 350.5m, 400m], conAcumulado);
    }

    [Fact]
    public void Enumerar_dos_veces_ejecuta_dos_veces_salvo_que_se_materialice()
    {
        Assert.Equal((2, 6), Rendimiento.EnumerarDosVeces([1, 2, 3], materializar: false));  // 3 elementos × 2 recorridos
        Assert.Equal((2, 3), Rendimiento.EnumerarDosVeces([1, 2, 3], materializar: true));   // una sola ejecución
    }
}
