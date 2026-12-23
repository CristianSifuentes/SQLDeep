/* ========================================================================
   Integrador · Nivel Muy avanzado · Ejercicios 81–100 · PostgreSQL
   ========================================================================

   Escenario de negocio:
     "Quiero UNA llamada que me dé el reporte ejecutivo de cualquier mes:
      KPIs contra el mismo mes del año anterior, las ventas día por día,
      las sucursales con pedidos raros, el producto estrella de cada país,
      la segmentación de clientes (RFM, Pareto, rachas, clientes perdidos),
      los productos que se compran juntos y la matriz de cohortes. Además,
      que me devuelva el resumen en JSON para mandarlo a otra aplicación."

   Versión PostgreSQL de sqlserver/Nivel Muy avanzado · 81–100/integrador_81-100.sql.
   Ejecútalo completo con psql:
       psql -d musa -f "postgresql/Nivel Muy avanzado · 81–100/integrador_81-100.sql"

   La gran diferencia: en SQL Server un procedimiento puede devolver VARIOS
   resultados (varios SELECT). En PostgreSQL no; la forma estándar es una
   función que devuelve CURSORES con nombre (SETOF refcursor): la llamas
   dentro de una transacción y lees cada resultado con FETCH ALL FROM …
   El corazón es lab.fn_ReporteEjecutivo (Ej. 100 ampliado).

     Parte 1 · Crear los objetos (esquema lab)
     Parte 2 · Usarlos: reporte, JSON, paginación, sargabilidad,
               concurrencia, calidad de datos e historial de precios
               (lo que escribe datos va dentro de BEGIN; … ROLLBACK;)
     Parte 3 · Limpieza

   Equivalencias que aparecen (marcadas con "PG:"):
     WITH (CTE recursiva)      -> WITH RECURSIVE; no existe MAXRECURSION
     DATEDIFF(day/month/quarter)-> resta de fechas / año*12+mes / año*4+trimestre
     PERCENTILE_CONT … OVER    -> PERCENTILE_CONT solo como agregado (GROUP BY)
     STDEV                     -> STDDEV
     PIVOT dinámico            -> COUNT(*) FILTER (WHERE …) armado con format('%I')
     QUOTENAME                 -> format('%I', nombre) / quote_ident
     FOR JSON / OPENJSON       -> jsonb_build_object, jsonb_agg / jsonb_to_recordset
     THROW 50010               -> RAISE EXCEPTION … USING ERRCODE = '50010'
     WITH NOCHECK              -> NOT VALID
     SYSTEM_VERSIONING         -> no existe: tabla de historial + trigger

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N:
    81  CTE recursiva                  91  RANK: top 1 por grupo con empates
    82  Gaps & islands                 92  FIRST_VALUE · LAST_VALUE
    83  RFM · NTILE · tabla temporal   93  Comparación interanual (YoY)
    84  Cohortes por trimestre         94  Churn de alto valor
    85  Market basket (self-join)      95  UPDATE atómico (sin sobreventa)
    86  Pareto (acumulado / total)     96  OFFSET vs keyset
    87  PERCENTILE_CONT (mediana)      97  Sargabilidad
    88  STDDEV() OVER · z-score        98  JSON de salida y de entrada
    89  Calidad de datos · FK compuesta 99 Historial de precios (versionado)
    90  PIVOT dinámico                100  Función integradora + validación
   ======================================================================== */
-- Conéctate a la base musa (psql -d musa).
SET client_min_messages = notice;


/* ************************************************************************
   PARTE 1 · CREAR LOS OBJETOS
   ************************************************************************ */
CREATE SCHEMA IF NOT EXISTS lab;

-- 1.1 Reservar stock sin sobreventa ------------------------------------- [Ej. 95]
CREATE OR REPLACE PROCEDURE lab.usp_ReservarStock (p_producto_id INT, p_cantidad INT)
LANGUAGE plpgsql
AS $$
BEGIN
    -- Leer y luego actualizar en DOS pasos deja una ventana: dos cajeros
    -- leen "queda 1" y los dos venden. Aquí la condición va DENTRO del
    -- UPDATE: comprobar y descontar es una sola operación atómica.
    UPDATE Productos
       SET Stock = Stock - p_cantidad
     WHERE ProductoID = p_producto_id
       AND Stock >= p_cantidad;

    IF NOT FOUND THEN                                                    -- PG: FOUND = "@@ROWCOUNT > 0"
        RAISE EXCEPTION 'Stock insuficiente: no se reservó nada.'
              USING ERRCODE = '50002';
    END IF;
END;
$$;

-- 1.2 Validar el periodo y devolver su primer día ----------------------- [Ej. 100]
CREATE OR REPLACE FUNCTION lab.fn_InicioPeriodo (p_anio INT, p_mes INT)
RETURNS DATE
LANGUAGE plpgsql IMMUTABLE
AS $$
BEGIN
    IF p_anio IS NULL OR p_mes IS NULL OR p_mes NOT BETWEEN 1 AND 12 OR p_anio NOT BETWEEN 2000 AND 2100 THEN
        RAISE EXCEPTION 'Parámetros inválidos: el mes debe ir de 1 a 12 y el año de 2000 a 2100.'
              USING ERRCODE = '50010';                                   -- PG: = THROW 50010
    END IF;
    RETURN make_date(p_anio, p_mes, 1);                                  -- PG: make_date = DATEFROMPARTS
END;
$$;

-- 1.3 KPIs del mes vs mismo mes del año anterior ------------------------ [Ej. 87/93/97/100]
CREATE OR REPLACE FUNCTION lab.fn_Kpis (p_anio INT, p_mes INT)
RETURNS TABLE (Periodo TEXT, Pedidos BIGINT, PedidosAnioAnterior BIGINT,
               Ventas NUMERIC, VentasAnioAnterior NUMERIC, DiferenciaYoY NUMERIC,
               CrecimientoPct NUMERIC, TicketPromedio NUMERIC, TicketMediana NUMERIC,
               ClientesDistintos BIGINT, ClientesNuevos BIGINT)
LANGUAGE sql STABLE
AS $$
    WITH P AS (                                                          -- [Ej. 97] límites sargables: [inicio, fin)
        SELECT lab.fn_InicioPeriodo(p_anio, p_mes)                                    AS Ini,
               (lab.fn_InicioPeriodo(p_anio, p_mes) + INTERVAL '1 month')::date        AS Fin,
               (lab.fn_InicioPeriodo(p_anio, p_mes) - INTERVAL '1 year')::date         AS IniAA,
               (lab.fn_InicioPeriodo(p_anio, p_mes) - INTERVAL '11 months')::date      AS FinAA
    ),
    V AS (
        SELECT pe.*, (pe.FechaPedido >= P.Ini AND pe.FechaPedido < P.Fin)     AS EsMes,
                     (pe.FechaPedido >= P.IniAA AND pe.FechaPedido < P.FinAA) AS EsMesAA
        FROM Pedidos pe CROSS JOIN P
        WHERE pe.Estado <> 'Cancelado'
          AND pe.FechaPedido < P.Fin
    ),
    K AS (
        SELECT COUNT(*) FILTER (WHERE EsMes)                     AS Pedidos,    -- [Ej. 93] agregación condicional:
               COUNT(*) FILTER (WHERE EsMesAA)                   AS PedidosAA,  -- dos periodos en UNA pasada
               COALESCE(SUM(Total) FILTER (WHERE EsMes), 0)      AS Ventas,
               COALESCE(SUM(Total) FILTER (WHERE EsMesAA), 0)    AS VentasAA,
               PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY Total)
                   FILTER (WHERE EsMes)                          AS Mediana,    -- [Ej. 87] PG: agregado, no ventana
               COUNT(DISTINCT ClienteID) FILTER (WHERE EsMes)    AS Clientes
        FROM V
    )
    SELECT TO_CHAR(P.Ini, 'YYYY-MM'),
           K.Pedidos, K.PedidosAA, K.Ventas, K.VentasAA,
           K.Ventas - K.VentasAA,
           ROUND((K.Ventas - K.VentasAA) * 100.0 / NULLIF(K.VentasAA, 0), 2),
           ROUND(K.Ventas / NULLIF(K.Pedidos, 0), 2),
           ROUND(K.Mediana::numeric, 2),
           K.Clientes,
           (SELECT COUNT(*) FROM (SELECT ClienteID FROM V GROUP BY ClienteID   -- primera compra de su vida
                                  HAVING MIN(FechaPedido) >= P.Ini) n)         -- en este mes
    FROM K CROSS JOIN P;
$$;

-- 1.4 Top 3 sucursales del mes vs el mes anterior ----------------------- [Ej. 100]
CREATE OR REPLACE FUNCTION lab.fn_TopSucursales (p_anio INT, p_mes INT)
RETURNS TABLE (Sucursal VARCHAR, VentasMes NUMERIC, VentasMesAnterior NUMERIC, VariacionPct NUMERIC)
LANGUAGE sql STABLE
AS $$
    WITH P AS (SELECT lab.fn_InicioPeriodo(p_anio, p_mes) AS Ini),
    S AS (
        SELECT s.NombreSucursal,
               COALESCE(SUM(pe.Total) FILTER (WHERE pe.FechaPedido >= P.Ini), 0) AS Mes,
               COALESCE(SUM(pe.Total) FILTER (WHERE pe.FechaPedido <  P.Ini), 0) AS Anterior
        FROM Pedidos pe
        JOIN Sucursales s ON s.SucursalID = pe.SucursalID
        CROSS JOIN P
        WHERE pe.Estado <> 'Cancelado'
          AND pe.FechaPedido >= P.Ini - INTERVAL '1 month'
          AND pe.FechaPedido <  P.Ini + INTERVAL '1 month'
        GROUP BY s.NombreSucursal
    )
    SELECT NombreSucursal, Mes, Anterior,
           ROUND((Mes - Anterior) * 100.0 / NULLIF(Anterior, 0), 2)
    FROM S
    WHERE Mes > 0
    ORDER BY Mes DESC
    LIMIT 3;
$$;

-- 1.5 El reporte ejecutivo: 9 resultados como cursores con nombre ------- [Ej. 100]
CREATE OR REPLACE FUNCTION lab.fn_ReporteEjecutivo (p_anio INT, p_mes INT)
RETURNS SETOF refcursor
LANGUAGE plpgsql
AS $$
DECLARE
    v_inicio  DATE := lab.fn_InicioPeriodo(p_anio, p_mes);              -- valida (50010) y calcula el inicio
    v_fin     DATE := (v_inicio + INTERVAL '1 month')::date;
    v_ini_anio DATE := make_date(p_anio, 1, 1);
    v_cols    TEXT;
    rs1 refcursor := 'rs1_kpis';                                         -- el NOMBRE con que harás FETCH
    rs2 refcursor := 'rs2_top_sucursales';
    rs3 refcursor := 'rs3_diario';
    rs4 refcursor := 'rs4_sucursales';
    rs5 refcursor := 'rs5_estrella_por_pais';
    rs6 refcursor := 'rs6_segmentos';
    rs7 refcursor := 'rs7_top_clientes';
    rs8 refcursor := 'rs8_canasta';
    rs9 refcursor := 'rs9_cohortes';
BEGIN
    -- Base: pedidos válidos hasta el fin del mes (no se mira el futuro)
    DROP TABLE IF EXISTS v;
    CREATE TEMP TABLE v ON COMMIT DROP AS                                -- se borra sola al terminar la transacción
    SELECT p.PedidoID, p.ClienteID, p.SucursalID, p.EmpleadoID, p.FechaPedido, p.Total
    FROM Pedidos p
    WHERE p.Estado <> 'Cancelado'
      AND p.FechaPedido < v_fin;                                         -- [Ej. 97] rango, no EXTRACT(…) = …

    /* ===== RS 1 y 2 · KPIs y top sucursales ============================= */
    OPEN rs1 FOR SELECT * FROM lab.fn_Kpis(p_anio, p_mes);
    RETURN NEXT rs1;
    OPEN rs2 FOR SELECT * FROM lab.fn_TopSucursales(p_anio, p_mes);
    RETURN NEXT rs2;

    /* ===== RS 3 · Ventas día por día (incluye días en cero) ============= [Ej. 81] */
    OPEN rs3 FOR
    WITH RECURSIVE Dias AS (                                             -- PG: RECURSIVE es obligatorio
        SELECT v_inicio AS Dia                                           -- ancla: primer día
        UNION ALL
        SELECT Dia + 1 FROM Dias                                         -- parte recursiva: +1 día …
        WHERE Dia + 1 < v_fin                                            -- … hasta el fin del mes
    )                                                                    -- (no hay MAXRECURSION: cuida tu condición)
    SELECT d.Dia,
           (ARRAY['lunes','martes','miércoles','jueves','viernes','sábado','domingo'])
               [EXTRACT(ISODOW FROM d.Dia)::int]                       AS DiaSemana,  -- ISODOW: 1 = lunes … 7 = domingo
           COUNT(v.PedidoID)                                           AS Pedidos,
           COALESCE(SUM(v.Total), 0)                                   AS Ventas,
           SUM(COALESCE(SUM(v.Total), 0)) OVER (ORDER BY d.Dia
                                                ROWS UNBOUNDED PRECEDING) AS Acumulado
    FROM Dias d
    LEFT JOIN v ON v.FechaPedido >= d.Dia
               AND v.FechaPedido <  d.Dia + 1
    GROUP BY d.Dia
    ORDER BY d.Dia;
    RETURN NEXT rs3;
    -- (Más simple en PostgreSQL: generate_series(v_inicio, v_fin - 1, INTERVAL '1 day'))

    /* ===== RS 4 · Sucursales en el año: mediana, anomalías, calidad ===== [Ej. 87/88/89] */
    OPEN rs4 FOR
    WITH Medianas AS (                                                   -- [Ej. 87] PG: PERCENTILE_CONT es agregado
        SELECT SucursalID,
               PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY Total) AS Mediana
        FROM v WHERE FechaPedido >= v_ini_anio
        GROUP BY SucursalID
    ),
    Stats AS (
        SELECT v.SucursalID, v.Total,
               e.SucursalID                                AS SucursalDelEmpleado,
               AVG(v.Total)    OVER (PARTITION BY v.SucursalID) AS Media,
               STDDEV(v.Total) OVER (PARTITION BY v.SucursalID) AS Desv            -- [Ej. 88] PG: STDDEV
        FROM v
        JOIN Empleados e ON e.EmpleadoID = v.EmpleadoID
        WHERE v.FechaPedido >= v_ini_anio
    )
    SELECT s.NombreSucursal                                            AS Sucursal,
           COUNT(*)                                                    AS Pedidos,
           ROUND(MAX(st.Media), 2)                                     AS Promedio,
           ROUND(MAX(m.Mediana)::numeric, 2)                           AS Mediana,
           ROUND(MAX(st.Media) / NULLIF(MAX(m.Mediana)::numeric, 0), 2) AS PromedioSobreMediana, -- > 1.5: pocos pedidos enormes
           COUNT(*) FILTER (WHERE (st.Total - st.Media) / NULLIF(st.Desv, 0) > 2) AS PedidosAnomalos, -- [Ej. 88] z > 2
           ROUND(MAX((st.Total - st.Media) / NULLIF(st.Desv, 0)), 2)   AS ZMaximo,
           COUNT(*) FILTER (WHERE st.SucursalDelEmpleado <> st.SucursalID) AS AtendidosPorOtraSucursal, -- [Ej. 89]
           ROUND(COUNT(*) FILTER (WHERE st.SucursalDelEmpleado <> st.SucursalID)
                 * 100.0 / COUNT(*), 2)                                AS PctOtraSucursal
    FROM Stats st
    JOIN Sucursales s ON s.SucursalID = st.SucursalID
    JOIN Medianas m   ON m.SucursalID = st.SucursalID
    GROUP BY s.NombreSucursal
    ORDER BY PromedioSobreMediana DESC NULLS LAST;
    RETURN NEXT rs4;

    /* ===== RS 5 · Producto estrella por país (con empates) ============== [Ej. 91] */
    OPEN rs5 FOR
    WITH Unidades AS (
        SELECT ps.NombrePais AS Pais, pr.NombreProducto AS Producto, SUM(d.Cantidad) AS Unidades,
               RANK() OVER (PARTITION BY ps.NombrePais                   -- RANK (no ROW_NUMBER): si dos empatan,
                            ORDER BY SUM(d.Cantidad) DESC) AS Puesto     -- los dos quedan en el puesto 1
        FROM v
        JOIN DetallePedidos d ON d.PedidoID    = v.PedidoID
        JOIN Productos pr     ON pr.ProductoID = d.ProductoID
        JOIN Sucursales s     ON s.SucursalID  = v.SucursalID
        JOIN Paises ps        ON ps.PaisID     = s.PaisID
        WHERE v.FechaPedido >= v_ini_anio
        GROUP BY ps.NombrePais, pr.NombreProducto
    )
    SELECT Pais, Producto, Unidades,
           COUNT(*) OVER (PARTITION BY Pais) AS EmpatadosEnElPais
    FROM Unidades
    WHERE Puesto = 1
    ORDER BY Pais, Producto;
    RETURN NEXT rs5;

    /* ===== RS 6 y 7 · Clientes: RFM + Pareto + rachas + 1.º/último + churn [Ej. 82/83/86/92/94] */
    DROP TABLE IF EXISTS rfm;
    CREATE TEMP TABLE rfm ON COMMIT DROP AS                              -- [Ej. 83] tabla temporal reutilizable
    SELECT v.ClienteID,
           v_fin - MAX(v.FechaPedido)::date      AS Recencia,            -- PG: fecha - fecha = días
           COUNT(*)                              AS Frecuencia,
           SUM(v.Total)                          AS Monetario,
           COUNT(*) FILTER (WHERE v.FechaPedido >= v_ini_anio - INTERVAL '1 year'
                              AND v.FechaPedido <  v_ini_anio) AS PedidosAnioAnterior,
           MAX(v.FechaPedido)                    AS UltimaCompra
    FROM v
    GROUP BY v.ClienteID;

    DROP TABLE IF EXISTS c360;
    CREATE TEMP TABLE c360 ON COMMIT DROP AS
    WITH Meses AS (                                                      -- [Ej. 82] gaps & islands
        SELECT DISTINCT ClienteID,
               EXTRACT(YEAR FROM FechaPedido) * 12
             + EXTRACT(MONTH FROM FechaPedido) AS NumMes                 -- PG: mes como número consecutivo
        FROM v                                                           --     (no hay DATEDIFF(month))
    ),
    Islas AS (
        SELECT ClienteID, NumMes,
               NumMes - ROW_NUMBER() OVER (PARTITION BY ClienteID ORDER BY NumMes) AS Isla
        FROM Meses
    ),
    Rachas AS (
        SELECT ClienteID, MAX(Largo) AS RachaMaxMeses
        FROM (SELECT ClienteID, Isla, COUNT(*) AS Largo FROM Islas GROUP BY ClienteID, Isla) r
        GROUP BY ClienteID
    ),
    Lineas AS (                                                          -- [Ej. 92] primer y último producto
        SELECT DISTINCT v.ClienteID,
               FIRST_VALUE(pr.NombreProducto) OVER w AS PrimerProducto,
               LAST_VALUE(pr.NombreProducto)  OVER w AS UltimoProducto   -- sin el marco completo, LAST_VALUE
        FROM v                                                           -- devolvería la fila ACTUAL
        JOIN DetallePedidos d ON d.PedidoID    = v.PedidoID
        JOIN Productos pr     ON pr.ProductoID = d.ProductoID
        WINDOW w AS (PARTITION BY v.ClienteID ORDER BY v.FechaPedido, d.DetalleID
                     ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING)
    ),
    Puntajes AS (
        SELECT r.*,
               NTILE(5) OVER (ORDER BY r.Recencia DESC, r.ClienteID) AS R,  -- [Ej. 83] 5 = compró hace poco
                                                                         -- (ClienteID desempata: sin él, NTILE reparte
                                                                         --  los empates al azar y cambia entre motores)
               NTILE(5) OVER (ORDER BY r.Frecuencia, r.ClienteID) AS F,           --          5 = compra mucho
               NTILE(5) OVER (ORDER BY r.Monetario, r.ClienteID) AS M,           --          5 = gasta mucho
               SUM(r.Monetario) OVER (ORDER BY r.Monetario DESC, r.ClienteID
                                      ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING)
                 * 100.0 / SUM(r.Monetario) OVER ()      AS PctAcumPrevio -- [Ej. 86] % acumulado ANTES de este cliente
        FROM rfm r
    )
    SELECT p.*,
           CASE WHEN p.R >= 4 AND p.F >= 4 AND p.M >= 4 THEN 'Campeón'
                WHEN p.R <= 2 AND p.F >= 4               THEN 'En riesgo'
                WHEN p.R <= 2 AND p.F <= 2               THEN 'Perdido'
                WHEN p.R >= 4 AND p.F <= 2               THEN 'Nuevo'
                ELSE 'Regular' END                                       AS Segmento,
           (COALESCE(p.PctAcumPrevio, 0) < 80)::int                      AS EnPareto80,      -- [Ej. 86]
           (p.PedidosAnioAnterior >= 2                                                       -- [Ej. 94] churn de alto valor:
            AND p.UltimaCompra < v_fin - INTERVAL '6 months')::int       AS PerdidoAltoValor, -- 6 meses sin volver
           ra.RachaMaxMeses, l.PrimerProducto, l.UltimoProducto
    FROM Puntajes p
    JOIN Rachas ra ON ra.ClienteID = p.ClienteID
    JOIN Lineas l  ON l.ClienteID  = p.ClienteID;

    OPEN rs6 FOR
    SELECT Segmento,
           COUNT(*)                                                  AS Clientes,
           SUM(Monetario)                                            AS Gasto,
           ROUND(SUM(Monetario) * 100.0 / SUM(SUM(Monetario)) OVER (), 2) AS PctGasto,
           SUM(EnPareto80)                                           AS EnElPareto80,
           SUM(PerdidoAltoValor)                                     AS PerdidosAltoValor,
           ROUND(AVG(RachaMaxMeses), 2)                              AS RachaMaxPromedio
    FROM c360
    GROUP BY Segmento
    ORDER BY Gasto DESC;
    RETURN NEXT rs6;

    OPEN rs7 FOR
    SELECT x.ClienteID, CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente, x.Segmento,
           x.R, x.F, x.M, x.Recencia, x.Frecuencia, x.Monetario,
           ROUND(COALESCE(x.PctAcumPrevio, 0), 2) AS PctAcumPrevio,
           x.RachaMaxMeses, x.PrimerProducto, x.UltimoProducto, x.PerdidoAltoValor
    FROM c360 x
    JOIN Clientes c ON c.ClienteID = x.ClienteID
    ORDER BY x.Monetario DESC
    LIMIT 10;
    RETURN NEXT rs7;

    /* ===== RS 8 · Productos que se compran juntos (en el año) =========== [Ej. 85] */
    OPEN rs8 FOR
    WITH Lin AS (
        SELECT DISTINCT d.PedidoID, d.ProductoID
        FROM DetallePedidos d
        JOIN v ON v.PedidoID = d.PedidoID
        WHERE v.FechaPedido >= v_ini_anio
    ),
    Pares AS (
        SELECT a.ProductoID AS A, b.ProductoID AS B, COUNT(*) AS Juntos
        FROM Lin a
        JOIN Lin b ON b.PedidoID = a.PedidoID                            -- self-join: la tabla contra sí misma
                  AND b.ProductoID > a.ProductoID                        -- > evita (A,A) y no repite (B,A)
        GROUP BY a.ProductoID, b.ProductoID
    )
    SELECT pa.NombreProducto AS ProductoA, pb.NombreProducto AS ProductoB, x.Juntos,
           ROUND(x.Juntos * 100.0 / (SELECT COUNT(*) FROM Lin WHERE ProductoID = x.A), 2) AS ConfianzaA_B
    FROM Pares x
    JOIN Productos pa ON pa.ProductoID = x.A
    JOIN Productos pb ON pb.ProductoID = x.B
    ORDER BY x.Juntos DESC, ConfianzaA_B DESC, ProductoA
    LIMIT 5;
    RETURN NEXT rs8;

    /* ===== RS 9 · Cohortes trimestrales con PIVOT dinámico ============== [Ej. 84/90] */
    DROP TABLE IF EXISTS coh;
    CREATE TEMP TABLE coh ON COMMIT DROP AS
    SELECT DISTINCT v.ClienteID,
           CONCAT(EXTRACT(YEAR FROM f.Primera), '-T', EXTRACT(QUARTER FROM f.Primera)) AS Cohorte,
           (EXTRACT(YEAR FROM v.FechaPedido) * 4 + EXTRACT(QUARTER FROM v.FechaPedido))   -- [Ej. 84] PG: trimestres
         - (EXTRACT(YEAR FROM f.Primera)     * 4 + EXTRACT(QUARTER FROM f.Primera)) AS N  -- desde su 1.ª compra
    FROM v
    JOIN (SELECT ClienteID, MIN(FechaPedido) AS Primera FROM v GROUP BY ClienteID) f
      ON f.ClienteID = v.ClienteID;

    SELECT STRING_AGG(format('COUNT(*) FILTER (WHERE N = %s) AS %I', N, 't' || N),   -- [Ej. 90] columnas desde los DATOS;
                      ', ' ORDER BY N)                                                --   %I = QUOTENAME
      INTO v_cols
    FROM (SELECT DISTINCT N FROM coh) t;

    OPEN rs9 FOR EXECUTE format(                                         -- PG: cursor sobre SQL dinámico
        'SELECT Cohorte, %s FROM coh GROUP BY Cohorte ORDER BY Cohorte', v_cols);
    RETURN NEXT rs9;
END;
$$;

-- 1.6 Resumen en JSON para otra aplicación ------------------------------ [Ej. 98]
CREATE OR REPLACE FUNCTION lab.fn_ResumenJson (p_anio INT, p_mes INT)
RETURNS JSONB
LANGUAGE sql STABLE
AS $$
    SELECT jsonb_build_object(                                           -- PG: = FOR JSON PATH
             'periodo', k.Periodo,
             'kpis', jsonb_build_object(                                 -- objeto anidado
                        'pedidos',              k.Pedidos,
                        'ventas',               k.Ventas,
                        'ventas_anio_anterior', k.VentasAnioAnterior,
                        'ticket_mediana',       k.TicketMediana,
                        'clientes_nuevos',      k.ClientesNuevos),
             'top_sucursales', (SELECT jsonb_agg(jsonb_build_object(     -- arreglo anidado
                                          'sucursal',      t.Sucursal,
                                          'ventas_mes',    t.VentasMes,
                                          'variacion_pct', t.VariacionPct)
                                        ORDER BY t.VentasMes DESC)
                                FROM lab.fn_TopSucursales(p_anio, p_mes) t))
    FROM lab.fn_Kpis(p_anio, p_mes) k;
$$;


/* ************************************************************************
   PARTE 2 · USARLOS
   ************************************************************************ */

-- 2.1 El reporte de diciembre 2024 -------------------------------------- [Ej. 100]
BEGIN;                                                                   -- los cursores viven dentro de la transacción
SELECT * FROM lab.fn_ReporteEjecutivo(2024, 12);                         -- devuelve los NOMBRES de los 9 cursores
FETCH ALL FROM rs1_kpis;
FETCH ALL FROM rs2_top_sucursales;
FETCH ALL FROM rs3_diario;
FETCH ALL FROM rs4_sucursales;
FETCH ALL FROM rs5_estrella_por_pais;
FETCH ALL FROM rs6_segmentos;
FETCH ALL FROM rs7_top_clientes;
FETCH ALL FROM rs8_canasta;
FETCH ALL FROM rs9_cohortes;
COMMIT;                                                                  -- cierra los cursores y borra las temporales

-- 2.2 El JSON y cómo leerlo de vuelta (OPENJSON) ------------------------ [Ej. 98]
SELECT jsonb_pretty(lab.fn_ResumenJson(2024, 12)) AS JsonDelReporte;

WITH J AS (SELECT lab.fn_ResumenJson(2024, 12) AS Doc)
SELECT Doc ->> 'periodo'             AS Periodo,                         -- PG: ->> = JSON_VALUE (texto)
       Doc -> 'kpis' ->> 'ventas'    AS Ventas                           --     ->  = baja un nivel
FROM J;

WITH J AS (SELECT lab.fn_ResumenJson(2024, 12) AS Doc)
SELECT s.*                                                               -- el arreglo, como tabla
FROM J,
     jsonb_to_recordset(J.Doc -> 'top_sucursales')                      -- PG: = OPENJSON … WITH (…)
         AS s (sucursal TEXT, ventas_mes NUMERIC, variacion_pct NUMERIC);

-- 2.3 Validación: un mes inválido lanza 50010 --------------------------- [Ej. 100]
DO $$
BEGIN
    PERFORM lab.fn_InicioPeriodo(2024, 13);                              -- PERFORM = ejecutar y descartar el resultado
EXCEPTION WHEN SQLSTATE '50010' THEN                                     -- se atrapa por su código
    RAISE NOTICE '2.3 SQLSTATE %: %', SQLSTATE, SQLERRM;
END;
$$;

-- 2.4 Paginación: página 3 (de 10 en 10) con OFFSET y con keyset --------- [Ej. 96]
SELECT p.PedidoID, p.FechaPedido, p.Total                                -- OFFSET: lee y DESCARTA 20 filas
FROM Pedidos p
ORDER BY p.FechaPedido DESC, p.PedidoID DESC
LIMIT 10 OFFSET 20;                                                      -- PG: también acepta OFFSET … FETCH NEXT …

WITH UltimoDePagina2 AS (
    SELECT FechaPedido, PedidoID
    FROM Pedidos
    ORDER BY FechaPedido DESC, PedidoID DESC
    LIMIT 1 OFFSET 19
)
SELECT p.PedidoID, p.FechaPedido, p.Total                                -- keyset: salta DIRECTO a la posición
FROM Pedidos p
WHERE (p.FechaPedido, p.PedidoID) < (SELECT FechaPedido, PedidoID FROM UltimoDePagina2)  -- PG: comparación de FILAS
ORDER BY p.FechaPedido DESC, p.PedidoID DESC                             --     (= fecha < x OR (fecha = x AND id < y))
LIMIT 10;

-- 2.5 Sargabilidad: mismas filas, distinta capacidad de usar índices ----- [Ej. 97]
SELECT
  (SELECT COUNT(*) FROM Pedidos  WHERE EXTRACT(YEAR FROM FechaPedido) = 2024
                                   AND EXTRACT(MONTH FROM FechaPedido) = 3)              AS a_NoSargable,
  (SELECT COUNT(*) FROM Pedidos  WHERE FechaPedido >= '2024-03-01' AND FechaPedido < '2024-04-01') AS a_Sargable,
  (SELECT COUNT(*) FROM Clientes WHERE LEFT(Apellido, 1) = 'G')                          AS b_NoSargable,
  (SELECT COUNT(*) FROM Clientes WHERE Apellido LIKE 'G%')                               AS b_Sargable,
  (SELECT COUNT(*) FROM Pedidos  WHERE CAST(Total AS INT) >= 1000)                       AS c_NoSargable,
  (SELECT COUNT(*) FROM Pedidos  WHERE Total >= 999.5)                                   AS c_Sargable;  -- CAST a INT redondea
-- PG: para que LIKE 'G%' use un índice btree con collation no "C", créalo
--     con text_pattern_ops: CREATE INDEX … ON Clientes (Apellido text_pattern_ops);

-- 2.6 Escribir datos: todo dentro de una transacción que se deshace -------
BEGIN;

-- a) Reserva sin sobreventa ------------------------------------------- [Ej. 95]
SELECT '2.6a antes' AS Paso, Stock FROM Productos WHERE ProductoID = 14;
CALL lab.usp_ReservarStock(14, 5);                                       -- alcanza: descuenta
SELECT '2.6a después de reservar 5' AS Paso, Stock FROM Productos WHERE ProductoID = 14;
DO $$
BEGIN
    CALL lab.usp_ReservarStock(14, 100);                                 -- no alcanza: 50002, no toca nada
EXCEPTION WHEN SQLSTATE '50002' THEN
    RAISE NOTICE '2.6a pedir 100 -> SQLSTATE %: % (stock sigue en %)',
        SQLSTATE, SQLERRM, (SELECT Stock FROM Productos WHERE ProductoID = 14);
END;
$$;

-- b) Calidad de datos: impedir empleados de otra sucursal ------------- [Ej. 89]
ALTER TABLE Empleados
    ADD CONSTRAINT uq_lab_empleado_sucursal UNIQUE (EmpleadoID, SucursalID);   -- la FK necesita una llave única
ALTER TABLE Pedidos
    ADD CONSTRAINT fk_lab_pedido_empleado_de_la_sucursal
    FOREIGN KEY (EmpleadoID, SucursalID) REFERENCES Empleados (EmpleadoID, SucursalID)
    NOT VALID;                                                           -- PG: NOT VALID = WITH NOCHECK (no revisa lo
                                                                         --     que ya existe, solo lo que llegue)
DO $$
BEGIN
    INSERT INTO Pedidos (ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total)
    SELECT 7, 8, e.EmpleadoID, LOCALTIMESTAMP(0), 'En proceso', 0       -- sucursal 8 con un empleado que NO es de la 8
    FROM Empleados e WHERE e.SucursalID <> 8 ORDER BY e.EmpleadoID LIMIT 1;
EXCEPTION WHEN foreign_key_violation THEN                                -- 23503 (en SQL Server: 547)
    RAISE NOTICE '2.6b FK compuesta -> SQLSTATE %: %', SQLSTATE, SQLERRM;
END;
$$;

ROLLBACK;                                                                -- deshace stock y restricciones
SELECT 'Tras ROLLBACK' AS Paso,
       (SELECT Stock FROM Productos WHERE ProductoID = 14)                AS StockProducto14,
       (SELECT COUNT(*) FROM pg_constraint
         WHERE conname = 'fk_lab_pedido_empleado_de_la_sucursal')         AS FkQueQuedan;

-- 2.7 Historial de precios (tabla "versionada" a mano) ------------------ [Ej. 99]
-- PG: no hay SYSTEM_VERSIONING. Se arma con una tabla de historial y un
--     trigger que guarda la versión anterior en cada UPDATE.
DROP TABLE IF EXISTS lab.ListaPrecios, lab.ListaPreciosHistorial;
CREATE TABLE lab.ListaPrecios (
    ProductoID  INT           PRIMARY KEY,
    Precio      NUMERIC(10,2) NOT NULL,
    ValidoDesde TIMESTAMP     NOT NULL DEFAULT clock_timestamp()
);
CREATE TABLE lab.ListaPreciosHistorial (
    ProductoID  INT           NOT NULL,
    Precio      NUMERIC(10,2) NOT NULL,
    ValidoDesde TIMESTAMP     NOT NULL,
    ValidoHasta TIMESTAMP     NOT NULL
);

CREATE OR REPLACE FUNCTION lab.trg_fn_Versionar()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO lab.ListaPreciosHistorial (ProductoID, Precio, ValidoDesde, ValidoHasta)
    VALUES (OLD.ProductoID, OLD.Precio, OLD.ValidoDesde, clock_timestamp());   -- OLD = la fila de antes
    NEW.ValidoDesde := clock_timestamp();                                -- NEW = la fila que va a quedar
    RETURN NEW;                                                          -- BEFORE … FOR EACH ROW: devuelve la fila
END;
$$;
CREATE TRIGGER trg_versionar
BEFORE UPDATE ON lab.ListaPrecios
FOR EACH ROW EXECUTE FUNCTION lab.trg_fn_Versionar();

INSERT INTO lab.ListaPrecios (ProductoID, Precio)
SELECT ProductoID, Precio FROM Productos;

UPDATE lab.ListaPrecios SET Precio = Precio * 1.10 WHERE ProductoID = 1; -- 1.er cambio
SELECT pg_sleep(1);                                                      -- (para que las versiones tengan horas distintas)
UPDATE lab.ListaPrecios SET Precio = Precio - 5    WHERE ProductoID = 1; -- 2.º cambio

SELECT ProductoID, Precio, ValidoDesde, NULL::timestamp AS ValidoHasta   -- = FOR SYSTEM_TIME ALL:
FROM lab.ListaPrecios WHERE ProductoID = 1                               --   versión actual …
UNION ALL
SELECT ProductoID, Precio, ValidoDesde, ValidoHasta                      --   … + historial
FROM lab.ListaPreciosHistorial WHERE ProductoID = 1
ORDER BY ValidoDesde;


/* ************************************************************************
   PARTE 3 · LIMPIEZA (comenta esta parte si quieres conservar los objetos)
   ************************************************************************ */
DROP SCHEMA IF EXISTS lab CASCADE;                                       -- funciones, procedimiento, tablas y trigger

/* ------------------------------------------------------------------------
   Para pensar:
   1) Llama a lab.fn_ReporteEjecutivo(2024, 2) y compara con el Ej. 100.
      ¿Qué cambia en las secciones "del año"? (pista: la tabla v nunca
      mira más allá del fin del mes)
   2) En RS 3 quita la condición "WHERE Dia + 1 < v_fin". Como PostgreSQL
      no tiene MAXRECURSION, ¿qué pasaría? (pista: Ej. 81)
   3) En "Lineas" quita el ROWS BETWEEN … del WINDOW. ¿Qué devuelve ahora
      LAST_VALUE? (pista: Ej. 92)
   4) En RS 5 cambia RANK por ROW_NUMBER. ¿Qué país pierde productos?
      (pista: Ej. 91)
   5) En usp_ReservarStock separa la lógica en SELECT Stock …; IF …;
      UPDATE …. ¿Qué podría pasar con dos sesiones a la vez? ¿Lo arreglaría
      un SELECT … FOR UPDATE? (pista: Ej. 95)
   6) ¿Por qué el keyset de 2.4 escala mejor que OFFSET en la página 5 000?
      (pista: Ej. 96)
   7) Intenta FETCH ALL FROM rs1_kpis después del COMMIT de 2.1. ¿Qué error
      da y por qué?
   ------------------------------------------------------------------------ */
