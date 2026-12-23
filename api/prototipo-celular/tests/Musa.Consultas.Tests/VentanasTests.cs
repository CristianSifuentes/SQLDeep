using Microsoft.EntityFrameworkCore;
using Musa.Consultas.Application;
using Musa.Consultas.Application.Ejercicios;
using Musa.Consultas.Application.Ventanas;
using Musa.Consultas.Infrastructure;

namespace Musa.Consultas.Tests;

/// <summary>Las funciones de ventana en memoria, contra los ejemplos del PDF (10, 10, 8) y contra SQL Server mismo.</summary>
public sealed class VentanasTests
{
    private static readonly int[] DiezDiezOcho = [10, 10, 8];

    [Fact]
    public void ROW_NUMBER_RANK_y_DENSE_RANK_con_empates_como_en_el_ejercicio_43()
    {
        Assert.Equal([1, 2, 3], DiezDiezOcho.ConNumeroDeFila().Select(x => x.Numero));
        Assert.Equal([1, 1, 3], DiezDiezOcho.ConRank(x => x).Select(x => x.Puesto));        // salta el 2
        Assert.Equal([1, 1, 2], DiezDiezOcho.ConDenseRank(x => x).Select(x => x.Puesto));   // no salta
    }

    [Fact]
    public void NTILE_da_una_fila_mas_a_los_primeros_grupos()
    {
        // 10 filas en 4 grupos: 3, 3, 2, 2 (como NTILE(4) de SQL Server).
        var grupos = Enumerable.Range(1, 10).ToList().ConNtile(4).GroupBy(x => x.Grupo).Select(g => g.Count());
        Assert.Equal([3, 3, 2, 2], grupos);
    }

    [Fact]
    public void LAG_y_LEAD_dan_null_en_los_bordes()
    {
        int?[] valores = [1, 2, 3];
        Assert.Equal([null, 1, 2], valores.ConAnterior().Select(x => x.Anterior));
        Assert.Equal([2, 3, null], valores.ConSiguiente().Select(x => x.Siguiente));
        Assert.Empty(Array.Empty<int>().ConSiguiente());
    }

    [Fact]
    public void El_promedio_movil_promedia_1_2_y_luego_3_filas()
    {
        decimal[] v = [3, 6, 9, 12];
        Assert.Equal([3m, 4.5m, 6m, 9m], v.ConPromedioMovil(x => x, 3).Select(x => x.Promedio));
    }

    [Fact]
    public void Redondear_como_CAST_es_hacia_afuera_no_al_par()
    {
        Assert.Equal(2.35m, ComoSql.Redondear(2.345m, 2));           // Math.Round(2.345m, 2) daría 2.34 (banquero)
        Assert.Equal(-2.35m, ComoSql.Redondear(-2.345m, 2));
        Assert.Equal(1, ComoSql.PromedioEntero([1, 2]));              // AVG de INT trunca
        Assert.Equal(1, ComoSql.MesesEntre(new DateOnly(2024, 1, 31), new DateOnly(2024, 2, 1)));   // DATEDIFF cuenta cambios de mes
    }

    [Fact]
    public void Diagnosticar_es_el_IF_ELSE_del_ejercicio_68()
    {
        Assert.Equal("No existe", NivelExperto.Diagnosticar(null, null));
        Assert.Equal("Reponer: Hierro Torso (stock 12)", NivelExperto.Diagnosticar(12, "Hierro Torso"));
        Assert.Equal("OK: Óleo", NivelExperto.Diagnosticar(20, "Óleo"));
    }

    [Fact]
    public void El_JSON_del_pedido_ida_y_vuelta_con_Utf8JsonReader()
    {
        var doc = new PedidoJson(1, new DateTime(2024, 12, 1), "Completado", 10m, new ClienteJson("A", "B", "a@b.c"),
                                 [new LineaPedidoJson("Uno", 2, 1.5m), new LineaPedidoJson("Dos", 1, 7m)]);
        var lineas = NivelMuyAvanzado.LeerLineas(NivelMuyAvanzado.Serializar(doc));
        Assert.Equal([new LineaJson("Uno", 2, 1.5m, 3m), new LineaJson("Dos", 1, 7m, 7m)], lineas);
    }

    [FactConMusa]
    public async Task La_mediana_en_memoria_coincide_con_PERCENTILE_CONT_de_SQL_Server()
    {
        var db = ConsultasModule.Crear(BaseMusa.Cadena!);
        var nativa = await NivelMuyAvanzado.E87_MedianaVsPromedio(db).ToListAsync();          // SQL a mano
        var totales = await db.Pedidos.Where(p => p.Estado != "Cancelado")
                                      .Select(p => new { p.Sucursal.NombreSucursal, p.Total }).ToListAsync();
        foreach (var fila in nativa)
        {
            var enMemoria = totales.Where(t => t.NombreSucursal == fila.NombreSucursal).Select(t => t.Total).PercentilContinuo(0.5);
            Assert.Equal(fila.Mediana, enMemoria, precision: 9);
        }
    }
}
