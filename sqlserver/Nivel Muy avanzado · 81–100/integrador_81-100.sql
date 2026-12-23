/* ========================================================================
   Integrador · Nivel Muy avanzado · Ejercicios 81–100
   ========================================================================

   Escenario de negocio:
     "Quiero UN procedimiento que me dé el reporte ejecutivo de cualquier
      mes: KPIs contra el mismo mes del año anterior, las ventas día por
      día, las sucursales con pedidos raros, el producto estrella de cada
      país, la segmentación de clientes (RFM, Pareto, rachas, clientes
      perdidos), los productos que se compran juntos y la matriz de
      cohortes. Además, que me devuelva el resumen en JSON para mandarlo a
      otra aplicación."

   El corazón es lab.usp_ReporteEjecutivo (Ej. 100 ampliado). Lo que no
   cabe en un reporte de solo lectura (concurrencia, restricciones,
   paginación, tablas temporales versionadas) va en la Parte 2.

     Parte 1 · Crear los objetos (esquema lab)
     Parte 2 · Usarlos: reporte, JSON, paginación, sargabilidad,
               concurrencia, calidad de datos y tabla versionada
               (lo que escribe datos va dentro de BEGIN TRAN … ROLLBACK)
     Parte 3 · Limpieza (coméntala si quieres conservar los objetos)

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N:
    81  CTE recursiva · MAXRECURSION   91  RANK: top 1 por grupo con empates
    82  Gaps & islands                 92  FIRST_VALUE · LAST_VALUE
    83  RFM · NTILE · #temporal        93  Comparación interanual (YoY)
    84  Cohortes · DATEDIFF(QUARTER)   94  Churn de alto valor
    85  Market basket (self-join)      95  UPDATE atómico (sin sobreventa)
    86  Pareto (acumulado / total)     96  OFFSET/FETCH vs keyset
    87  PERCENTILE_CONT (mediana)      97  Sargabilidad
    88  STDEV() OVER · z-score         98  FOR JSON PATH · OPENJSON
    89  Calidad de datos · FK compuesta 99 Tabla temporal versionada
    90  PIVOT dinámico                100  Proc integrador + THROW
   ======================================================================== */
USE Musa;
GO
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* ************************************************************************
   PARTE 1 · CREAR LOS OBJETOS
   ************************************************************************ */
IF SCHEMA_ID(N'lab') IS NULL
    EXEC (N'CREATE SCHEMA lab');
GO

-- 1.1 Reservar stock sin sobreventa ------------------------------------- [Ej. 95]
CREATE OR ALTER PROCEDURE lab.usp_ReservarStock
    @ProductoID INT,
    @Cantidad   INT
AS
BEGIN
    SET NOCOUNT ON;
    -- Leer y luego actualizar en DOS pasos deja una ventana: dos cajeros
    -- leen "queda 1" y los dos venden. Aquí la condición va DENTRO del
    -- UPDATE: comprobar y descontar es una sola operación atómica.
    UPDATE Productos
       SET Stock = Stock - @Cantidad
     WHERE ProductoID = @ProductoID
       AND Stock >= @Cantidad;

    IF @@ROWCOUNT = 0                                                    -- 0 filas = no alcanzó (o no existe)
        THROW 50002, N'Stock insuficiente: no se reservó nada.', 1;
END;
GO

-- 1.2 El reporte ejecutivo ---------------------------------------------- [Ej. 100]
CREATE OR ALTER PROCEDURE lab.usp_ReporteEjecutivo
    @Anio INT,
    @Mes  INT,
    @Json NVARCHAR(MAX) = NULL OUTPUT                                    -- [Ej. 98] resumen para otra aplicación
AS
BEGIN
    SET NOCOUNT ON;

    -- ---------- Validación ---------------------------------------------- [Ej. 100]
    IF @Anio IS NULL OR @Mes IS NULL OR @Mes NOT BETWEEN 1 AND 12 OR @Anio NOT BETWEEN 2000 AND 2100
        THROW 50010, N'Parámetros inválidos: @Mes debe ir de 1 a 12 y @Anio de 2000 a 2100.', 1;

    -- ---------- Límites del periodo (siempre rangos sargables) ----------- [Ej. 97]
    DECLARE @Inicio   DATE = DATEFROMPARTS(@Anio, @Mes, 1);              -- en vez de YEAR(x) = … AND MONTH(x) = …
    DECLARE @Fin      DATE = DATEADD(month, 1, @Inicio);                 -- [Inicio, Fin)  -> puede usar índices
    DECLARE @IniAnio  DATE = DATEFROMPARTS(@Anio, 1, 1);
    DECLARE @IniPrev  DATE = DATEADD(month, -1, @Inicio);                -- mes anterior
    DECLARE @InicioAA DATE = DATEADD(year, -1, @Inicio);                 -- mismo mes, año anterior
    DECLARE @FinAA    DATE = DATEADD(year, -1, @Fin);

    -- Base: pedidos válidos hasta el fin del mes (no se mira el futuro)
    DROP TABLE IF EXISTS #V;
    SELECT p.PedidoID, p.ClienteID, p.SucursalID, p.EmpleadoID, p.FechaPedido, p.Total
    INTO #V
    FROM Pedidos p
    WHERE p.Estado <> N'Cancelado'
      AND p.FechaPedido < @Fin;
    CREATE CLUSTERED INDEX IX_V ON #V (FechaPedido, PedidoID);

    /* ===== RS 1 · KPIs del mes vs mismo mes del año anterior ============ [Ej. 93/100] */
    DECLARE @Pedidos INT, @PedidosAA INT, @Ventas DECIMAL(12,2), @VentasAA DECIMAL(12,2),
            @Clientes INT, @Nuevos INT, @Mediana DECIMAL(12,2);

    SELECT @Pedidos   = SUM(CASE WHEN v.FechaPedido >= @Inicio THEN 1 ELSE 0 END),    -- agregación condicional:
           @PedidosAA = SUM(CASE WHEN v.FechaPedido >= @InicioAA                       -- dos periodos en UNA pasada
                                  AND v.FechaPedido <  @FinAA  THEN 1 ELSE 0 END),
           @Ventas    = ISNULL(SUM(CASE WHEN v.FechaPedido >= @Inicio THEN v.Total END), 0),
           @VentasAA  = ISNULL(SUM(CASE WHEN v.FechaPedido >= @InicioAA
                                         AND v.FechaPedido <  @FinAA  THEN v.Total END), 0),
           @Clientes  = COUNT(DISTINCT CASE WHEN v.FechaPedido >= @Inicio THEN v.ClienteID END)
    FROM #V v;

    SELECT @Nuevos = COUNT(*)                                            -- primera compra de su vida en este mes
    FROM (SELECT ClienteID FROM #V GROUP BY ClienteID
          HAVING MIN(FechaPedido) >= @Inicio) AS n;

    SELECT TOP (1) @Mediana = PERCENTILE_CONT(0.5)                       -- [Ej. 87] mediana del ticket del mes
                              WITHIN GROUP (ORDER BY v.Total) OVER ()
    FROM #V v WHERE v.FechaPedido >= @Inicio;

    SELECT CONCAT(@Anio, '-', FORMAT(@Mes, '00'))                     AS Periodo,
           @Pedidos AS Pedidos, @PedidosAA AS PedidosAnioAnterior,
           @Ventas  AS Ventas,  @VentasAA  AS VentasAnioAnterior,
           @Ventas - @VentasAA                                         AS DiferenciaYoY,   -- [Ej. 93]
           CAST((@Ventas - @VentasAA) * 100.0 / NULLIF(@VentasAA, 0) AS DECIMAL(8,2)) AS CrecimientoPct,
           CAST(@Ventas / NULLIF(@Pedidos, 0) AS DECIMAL(12,2))        AS TicketPromedio,
           @Mediana                                                    AS TicketMediana,   -- [Ej. 87]
           @Clientes AS ClientesDistintos, @Nuevos AS ClientesNuevos;

    /* ===== RS 2 · Top 3 sucursales del mes vs el mes anterior =========== [Ej. 100] */
    DECLARE @TopSuc TABLE (Sucursal NVARCHAR(100), VentasMes DECIMAL(12,2),
                           VentasMesAnterior DECIMAL(12,2), VariacionPct DECIMAL(8,2));
    INSERT INTO @TopSuc
    SELECT TOP (3) s.NombreSucursal,
           SUM(CASE WHEN v.FechaPedido >= @Inicio THEN v.Total ELSE 0 END),
           SUM(CASE WHEN v.FechaPedido <  @Inicio THEN v.Total ELSE 0 END),
           CAST((SUM(CASE WHEN v.FechaPedido >= @Inicio THEN v.Total ELSE 0 END)
                - SUM(CASE WHEN v.FechaPedido <  @Inicio THEN v.Total ELSE 0 END)) * 100.0
                / NULLIF(SUM(CASE WHEN v.FechaPedido < @Inicio THEN v.Total ELSE 0 END), 0) AS DECIMAL(8,2))
    FROM #V v
    JOIN Sucursales s ON s.SucursalID = v.SucursalID
    WHERE v.FechaPedido >= @IniPrev                                      -- mes anterior + mes actual
    GROUP BY s.NombreSucursal
    HAVING SUM(CASE WHEN v.FechaPedido >= @Inicio THEN v.Total ELSE 0 END) > 0
    ORDER BY 2 DESC;
    SELECT * FROM @TopSuc ORDER BY VentasMes DESC;

    /* ===== RS 3 · Ventas día por día (incluye días en cero) ============= [Ej. 81] */
    WITH Dias AS (
        SELECT @Inicio AS Dia                                            -- ancla: primer día
        UNION ALL
        SELECT DATEADD(day, 1, Dia) FROM Dias                            -- parte recursiva: +1 día …
        WHERE DATEADD(day, 1, Dia) < @Fin                                -- … hasta el fin del mes
    )
    SELECT d.Dia,
           CHOOSE(DATEDIFF(day, '19000101', d.Dia) % 7 + 1,              -- 1900-01-01 fue lunes: no depende
                  N'lunes', N'martes', N'miércoles', N'jueves',          -- de SET DATEFIRST ni del idioma
                  N'viernes', N'sábado', N'domingo')                AS DiaSemana,
           COUNT(v.PedidoID)                                         AS Pedidos,
           ISNULL(SUM(v.Total), 0)                                   AS Ventas,
           SUM(ISNULL(SUM(v.Total), 0)) OVER (ORDER BY d.Dia
                                              ROWS UNBOUNDED PRECEDING) AS Acumulado
    FROM Dias d
    LEFT JOIN #V v ON v.FechaPedido >= d.Dia
                  AND v.FechaPedido <  DATEADD(day, 1, d.Dia)
    GROUP BY d.Dia
    ORDER BY d.Dia
    OPTION (MAXRECURSION 31);                                            -- [Ej. 81] tope de vueltas (default 100)

    /* ===== RS 4 · Sucursales en el año: mediana, anomalías, calidad ===== [Ej. 87/88/89] */
    WITH Stats AS (
        SELECT v.SucursalID, v.Total,
               e.SucursalID                                              AS SucursalDelEmpleado,
               AVG(v.Total)   OVER (PARTITION BY v.SucursalID)           AS Media,
               STDEV(v.Total) OVER (PARTITION BY v.SucursalID)           AS Desv,      -- [Ej. 88]
               PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY v.Total)
                              OVER (PARTITION BY v.SucursalID)           AS Mediana    -- [Ej. 87]
        FROM #V v
        JOIN Empleados e ON e.EmpleadoID = v.EmpleadoID
        WHERE v.FechaPedido >= @IniAnio
    )
    SELECT s.NombreSucursal                                              AS Sucursal,
           COUNT(*)                                                      AS Pedidos,
           CAST(MAX(st.Media)   AS DECIMAL(12,2))                        AS Promedio,
           CAST(MAX(st.Mediana) AS DECIMAL(12,2))                        AS Mediana,
           CAST(MAX(st.Media) / NULLIF(MAX(st.Mediana), 0) AS DECIMAL(6,2)) AS PromedioSobreMediana, -- > 1.5: pocos pedidos enormes
           SUM(CASE WHEN (st.Total - st.Media) / NULLIF(st.Desv, 0) > 2                              -- [Ej. 88] z-score > 2
                    THEN 1 ELSE 0 END)                                   AS PedidosAnomalos,
           CAST(MAX((st.Total - st.Media) / NULLIF(st.Desv, 0)) AS DECIMAL(6,2)) AS ZMaximo,
           SUM(CASE WHEN st.SucursalDelEmpleado <> st.SucursalID                                      -- [Ej. 89] empleado de OTRA sucursal
                    THEN 1 ELSE 0 END)                                   AS AtendidosPorOtraSucursal,
           CAST(SUM(CASE WHEN st.SucursalDelEmpleado <> st.SucursalID THEN 1 ELSE 0 END)
                * 100.0 / COUNT(*) AS DECIMAL(5,2))                      AS PctOtraSucursal
    FROM Stats st
    JOIN Sucursales s ON s.SucursalID = st.SucursalID
    GROUP BY s.NombreSucursal
    ORDER BY PromedioSobreMediana DESC;

    /* ===== RS 5 · Producto estrella por país (con empates) ============== [Ej. 91] */
    WITH Unidades AS (
        SELECT ps.NombrePais AS Pais, pr.NombreProducto AS Producto, SUM(d.Cantidad) AS Unidades,
               RANK() OVER (PARTITION BY ps.NombrePais                   -- RANK (no ROW_NUMBER): si dos empatan,
                            ORDER BY SUM(d.Cantidad) DESC) AS Puesto     -- los dos quedan en el puesto 1
        FROM #V v
        JOIN DetallePedidos d ON d.PedidoID    = v.PedidoID
        JOIN Productos pr     ON pr.ProductoID = d.ProductoID
        JOIN Sucursales s     ON s.SucursalID  = v.SucursalID
        JOIN Paises ps        ON ps.PaisID     = s.PaisID
        WHERE v.FechaPedido >= @IniAnio
        GROUP BY ps.NombrePais, pr.NombreProducto
    )
    SELECT Pais, Producto, Unidades,
           COUNT(*) OVER (PARTITION BY Pais) AS EmpatadosEnElPais
    FROM Unidades
    WHERE Puesto = 1
    ORDER BY Pais, Producto;

    /* ===== RS 6 y 7 · Clientes: RFM + Pareto + rachas + 1er/último + churn [Ej. 82/83/86/92/94] */
    DROP TABLE IF EXISTS #RFM;
    SELECT v.ClienteID,
           DATEDIFF(day, MAX(v.FechaPedido), @Fin) AS Recencia,          -- [Ej. 83] días desde su última compra
           COUNT(*)                                AS Frecuencia,
           SUM(v.Total)                            AS Monetario,
           SUM(CASE WHEN v.FechaPedido >= DATEADD(year, -1, @IniAnio)
                     AND v.FechaPedido <  @IniAnio THEN 1 ELSE 0 END) AS PedidosAnioAnterior,
           MAX(v.FechaPedido)                      AS UltimaCompra
    INTO #RFM                                                            -- [Ej. 83] #temporal: se reutiliza abajo
    FROM #V v
    GROUP BY v.ClienteID;

    -- Rachas de meses consecutivos (gaps & islands) ---------------------- [Ej. 82]
    WITH Meses AS (
        SELECT DISTINCT v.ClienteID,
               DATEDIFF(month, '20000101', v.FechaPedido) AS NumMes       -- mes como número consecutivo
        FROM #V v
    ),
    Islas AS (
        SELECT ClienteID, NumMes,
               NumMes - ROW_NUMBER() OVER (PARTITION BY ClienteID          -- meses seguidos -> misma diferencia
                                           ORDER BY NumMes) AS Isla        -- = misma "isla"
        FROM Meses
    ),
    Rachas AS (
        SELECT ClienteID, MAX(Largo) AS RachaMaxMeses
        FROM (SELECT ClienteID, Isla, COUNT(*) AS Largo FROM Islas GROUP BY ClienteID, Isla) AS r
        GROUP BY ClienteID
    ),
    -- Primer y último producto comprado ---------------------------------- [Ej. 92]
    Lineas AS (
        SELECT DISTINCT v.ClienteID,
               FIRST_VALUE(pr.NombreProducto) OVER w AS PrimerProducto,
               LAST_VALUE(pr.NombreProducto)  OVER w AS UltimoProducto     -- sin el marco completo, LAST_VALUE
        FROM #V v                                                          -- devolvería la fila ACTUAL
                                                                           -- (WINDOW w = ventana con nombre, SQL Server 2022+)
        JOIN DetallePedidos d ON d.PedidoID    = v.PedidoID
        JOIN Productos pr     ON pr.ProductoID = d.ProductoID
        WINDOW w AS (PARTITION BY v.ClienteID ORDER BY v.FechaPedido, d.DetalleID
                     ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING)
    ),
    Puntajes AS (
        SELECT r.*,
               NTILE(5) OVER (ORDER BY r.Recencia DESC, r.ClienteID)  AS R,  -- [Ej. 83] 5 = compró hace poco
                                                                         -- (ClienteID desempata: sin él, NTILE reparte
                                                                         --  los empates al azar y cambia entre motores)
               NTILE(5) OVER (ORDER BY r.Frecuencia, r.ClienteID) AS F,           --          5 = compra mucho
               NTILE(5) OVER (ORDER BY r.Monetario, r.ClienteID) AS M,           --          5 = gasta mucho
               SUM(r.Monetario) OVER (ORDER BY r.Monetario DESC, r.ClienteID
                                      ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING)
                 * 100.0 / SUM(r.Monetario) OVER ()       AS PctAcumPrevio  -- [Ej. 86] % acumulado ANTES de este cliente
        FROM #RFM r
    ),
    Clientes360 AS (
        SELECT p.*,
               CASE WHEN p.R >= 4 AND p.F >= 4 AND p.M >= 4 THEN N'Campeón'
                    WHEN p.R <= 2 AND p.F >= 4               THEN N'En riesgo'
                    WHEN p.R <= 2 AND p.F <= 2               THEN N'Perdido'
                    WHEN p.R >= 4 AND p.F <= 2               THEN N'Nuevo'
                    ELSE N'Regular' END                                    AS Segmento,
               CASE WHEN ISNULL(p.PctAcumPrevio, 0) < 80 THEN 1 ELSE 0 END AS EnPareto80,  -- [Ej. 86] los que llevan al 80 %
               CASE WHEN p.PedidosAnioAnterior >= 2                                         -- [Ej. 94] churn de alto valor:
                     AND p.UltimaCompra < DATEADD(month, -6, @Fin)                          -- compraba seguido y lleva
                    THEN 1 ELSE 0 END                                       AS PerdidoAltoValor, -- 6 meses sin volver
               ra.RachaMaxMeses, l.PrimerProducto, l.UltimoProducto
        FROM Puntajes p
        JOIN Rachas ra ON ra.ClienteID = p.ClienteID
        JOIN Lineas l  ON l.ClienteID  = p.ClienteID
    )
    SELECT * INTO #C360 FROM Clientes360;

    -- RS 6: resumen por segmento
    SELECT Segmento,
           COUNT(*)                                              AS Clientes,
           SUM(Monetario)                                        AS Gasto,
           CAST(SUM(Monetario) * 100.0 / SUM(SUM(Monetario)) OVER () AS DECIMAL(5,2)) AS PctGasto,
           SUM(EnPareto80)                                       AS EnElPareto80,
           SUM(PerdidoAltoValor)                                 AS PerdidosAltoValor,
           CAST(AVG(RachaMaxMeses * 1.0) AS DECIMAL(4,2))        AS RachaMaxPromedio
    FROM #C360
    GROUP BY Segmento
    ORDER BY Gasto DESC;

    -- RS 7: los 10 mejores clientes con su ficha completa
    SELECT TOP (10)
           x.ClienteID, CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente, x.Segmento,
           x.R, x.F, x.M, x.Recencia, x.Frecuencia, x.Monetario,
           CAST(ISNULL(x.PctAcumPrevio, 0) AS DECIMAL(5,2)) AS PctAcumPrevio,
           x.RachaMaxMeses, x.PrimerProducto, x.UltimoProducto, x.PerdidoAltoValor
    FROM #C360 x
    JOIN Clientes c ON c.ClienteID = x.ClienteID
    ORDER BY x.Monetario DESC;

    /* ===== RS 8 · Productos que se compran juntos (en el año) =========== [Ej. 85] */
    WITH Lin AS (
        SELECT DISTINCT d.PedidoID, d.ProductoID
        FROM DetallePedidos d
        JOIN #V v ON v.PedidoID = d.PedidoID
        WHERE v.FechaPedido >= @IniAnio
    ),
    Pares AS (
        SELECT a.ProductoID AS A, b.ProductoID AS B, COUNT(*) AS Juntos
        FROM Lin a
        JOIN Lin b ON b.PedidoID = a.PedidoID                            -- self-join: la tabla contra sí misma
                  AND b.ProductoID > a.ProductoID                        -- > evita (A,A) y no repite (B,A)
        GROUP BY a.ProductoID, b.ProductoID
    )
    SELECT TOP (5)
           pa.NombreProducto AS ProductoA, pb.NombreProducto AS ProductoB, x.Juntos,
           CAST(x.Juntos * 100.0 / (SELECT COUNT(*) FROM Lin WHERE ProductoID = x.A)
                AS DECIMAL(5,2)) AS ConfianzaA_B                         -- de los pedidos con A, % que también tiene B
    FROM Pares x
    JOIN Productos pa ON pa.ProductoID = x.A
    JOIN Productos pb ON pb.ProductoID = x.B
    ORDER BY x.Juntos DESC, ConfianzaA_B DESC, ProductoA;

    /* ===== RS 9 · Cohortes trimestrales con PIVOT dinámico ============== [Ej. 84/90] */
    DROP TABLE IF EXISTS #Coh;
    SELECT DISTINCT v.ClienteID,
           CONCAT(YEAR(f.Primera), '-T', DATEPART(quarter, f.Primera))    AS Cohorte,
           DATEDIFF(quarter, f.Primera, v.FechaPedido)                    AS N   -- trimestres desde su 1.ª compra
    INTO #Coh
    FROM #V v
    JOIN (SELECT ClienteID, MIN(FechaPedido) AS Primera FROM #V GROUP BY ClienteID) AS f
      ON f.ClienteID = v.ClienteID;

    DECLARE @cols NVARCHAR(MAX), @sql NVARCHAR(MAX);
    SELECT @cols = STRING_AGG(QUOTENAME(CONCAT('T', N)), N', ')          -- [Ej. 90] columnas desde los DATOS:
                   WITHIN GROUP (ORDER BY N)                             --          [T0], [T1], … [Tn]
    FROM (SELECT DISTINCT N FROM #Coh) AS t;                             -- QUOTENAME protege los nombres

    SET @sql = N'
SELECT Cohorte, ' + @cols + N'
FROM (SELECT Cohorte, CONCAT(''T'', N) AS T, ClienteID FROM #Coh) AS s
PIVOT (COUNT(ClienteID) FOR T IN (' + @cols + N')) AS p
ORDER BY Cohorte;';
    EXEC sys.sp_executesql @sql;                                         -- el SQL dinámico ve las #temporales del proc

    /* ===== @Json · resumen para otra aplicación ========================= [Ej. 98] */
    SET @Json = (
        SELECT CONCAT(@Anio, '-', FORMAT(@Mes, '00')) AS Periodo,
               @Pedidos  AS [Kpis.Pedidos],                              -- el punto anida: {"Kpis":{"Pedidos":…}}
               @Ventas   AS [Kpis.Ventas],
               @VentasAA AS [Kpis.VentasAnioAnterior],
               @Mediana  AS [Kpis.TicketMediana],
               @Nuevos   AS [Kpis.ClientesNuevos],
               (SELECT Sucursal, VentasMes, VariacionPct
                  FROM @TopSuc ORDER BY VentasMes DESC
                   FOR JSON PATH)                   AS TopSucursales,    -- subconsulta FOR JSON = arreglo anidado
               (SELECT Segmento, COUNT(*) AS Clientes, SUM(Monetario) AS Gasto
                  FROM #C360 GROUP BY Segmento
                   FOR JSON PATH)                   AS Segmentos
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER                             -- un objeto, no un arreglo de 1
    );
END;
GO


/* ************************************************************************
   PARTE 2 · USARLOS
   ************************************************************************ */

-- 2.1 El reporte de diciembre 2024 + leer su JSON con OPENJSON ------------ [Ej. 98/100]
DECLARE @J NVARCHAR(MAX);
EXEC lab.usp_ReporteEjecutivo @Anio = 2024, @Mes = 12, @Json = @J OUTPUT;

SELECT @J AS JsonDelReporte, ISJSON(@J) AS EsJsonValido;

SELECT JSON_VALUE(@J, '$.Periodo')     AS Periodo,                       -- un valor suelto
       JSON_VALUE(@J, '$.Kpis.Ventas') AS Ventas;

SELECT s.*                                                               -- el arreglo, como tabla
FROM OPENJSON(@J, '$.TopSucursales')
     WITH (Sucursal     NVARCHAR(100) '$.Sucursal',
           VentasMes    DECIMAL(12,2) '$.VentasMes',
           VariacionPct DECIMAL(8,2)  '$.VariacionPct') AS s;
GO

-- 2.2 Validación: un mes inválido lanza 50010 ---------------------------- [Ej. 100]
BEGIN TRY
    EXEC lab.usp_ReporteEjecutivo @Anio = 2024, @Mes = 13;
END TRY
BEGIN CATCH
    SELECT N'2.2' AS Paso, ERROR_NUMBER() AS Numero, ERROR_MESSAGE() AS Mensaje;
END CATCH;
GO

-- 2.3 Paginación: página 3 (de 10 en 10) con OFFSET y con keyset --------- [Ej. 96]
SELECT p.PedidoID, p.FechaPedido, p.Total                                -- OFFSET: lee y DESCARTA 20 filas
FROM Pedidos p
ORDER BY p.FechaPedido DESC, p.PedidoID DESC
OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY;

DECLARE @UltFecha DATETIME2(0), @UltID INT;                              -- último pedido de la página 2
SELECT @UltFecha = FechaPedido, @UltID = PedidoID
FROM Pedidos
ORDER BY FechaPedido DESC, PedidoID DESC
OFFSET 19 ROWS FETCH NEXT 1 ROW ONLY;

SELECT TOP (10) p.PedidoID, p.FechaPedido, p.Total                       -- keyset: salta DIRECTO a la posición
FROM Pedidos p
WHERE p.FechaPedido < @UltFecha
   OR (p.FechaPedido = @UltFecha AND p.PedidoID < @UltID)                -- desempate por ID
ORDER BY p.FechaPedido DESC, p.PedidoID DESC;
GO

-- 2.4 Sargabilidad: mismas filas, distinta capacidad de usar índices ----- [Ej. 97]
SELECT
  (SELECT COUNT(*) FROM Pedidos WHERE YEAR(FechaPedido) = 2024 AND MONTH(FechaPedido) = 3)      AS a_NoSargable,
  (SELECT COUNT(*) FROM Pedidos WHERE FechaPedido >= '2024-03-01' AND FechaPedido < '2024-04-01') AS a_Sargable,
  (SELECT COUNT(*) FROM Clientes WHERE LEFT(Apellido, 1) = 'G')                                   AS b_NoSargable,
  (SELECT COUNT(*) FROM Clientes WHERE Apellido LIKE 'G%')                                        AS b_Sargable,
  (SELECT COUNT(*) FROM Pedidos WHERE CAST(Total AS INT) >= 1000)                                 AS c_NoSargable,
  (SELECT COUNT(*) FROM Pedidos WHERE Total >= 999.5)                    AS c_Sargable;  -- CAST a INT redondea: 999.50 -> 1000
GO

-- 2.5 Escribir datos: todo dentro de una transacción que se deshace -------
BEGIN TRAN;

-- a) Reserva sin sobreventa ------------------------------------------- [Ej. 95]
SELECT N'2.5a antes' AS Paso, Stock FROM Productos WHERE ProductoID = 14;
EXEC lab.usp_ReservarStock @ProductoID = 14, @Cantidad = 5;              -- alcanza: descuenta
SELECT N'2.5a después de reservar 5' AS Paso, Stock FROM Productos WHERE ProductoID = 14;
BEGIN TRY
    EXEC lab.usp_ReservarStock @ProductoID = 14, @Cantidad = 100;        -- no alcanza: 50002, no toca nada
END TRY
BEGIN CATCH
    SELECT N'2.5a pedir 100' AS Paso, ERROR_NUMBER() AS Numero, ERROR_MESSAGE() AS Mensaje,
           (SELECT Stock FROM Productos WHERE ProductoID = 14) AS StockSinCambios;
END CATCH;

-- b) Calidad de datos: impedir empleados de otra sucursal ------------- [Ej. 89]
ALTER TABLE Empleados
    ADD CONSTRAINT UQ_lab_Empleado_Sucursal UNIQUE (EmpleadoID, SucursalID);   -- la FK necesita una llave única
ALTER TABLE Pedidos WITH NOCHECK                                         -- NOCHECK: no valida lo que ya existe,
    ADD CONSTRAINT FK_lab_Pedido_EmpleadoDeLaSucursal                    -- solo lo que llegue desde ahora
    FOREIGN KEY (EmpleadoID, SucursalID) REFERENCES Empleados (EmpleadoID, SucursalID);

BEGIN TRY
    INSERT INTO Pedidos (ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total)
    SELECT 7, 8, e.EmpleadoID, SYSDATETIME(), N'En proceso', 0           -- sucursal 8 con un empleado que NO es de la 8
    FROM (SELECT TOP (1) EmpleadoID FROM Empleados WHERE SucursalID <> 8 ORDER BY EmpleadoID) AS e;
END TRY
BEGIN CATCH
    SELECT N'2.5b FK compuesta' AS Paso, ERROR_NUMBER() AS Numero, ERROR_MESSAGE() AS Mensaje;   -- 547
END CATCH;

ROLLBACK;                                                                -- deshace stock y restricciones
SELECT N'Tras ROLLBACK' AS Paso,
       (SELECT Stock FROM Productos WHERE ProductoID = 14) AS StockProducto14,
       OBJECT_ID(N'FK_lab_Pedido_EmpleadoDeLaSucursal')    AS LaFkYaNoExiste;
GO

-- 2.6 Tabla temporal versionada: historial de precios ------------------ [Ej. 99]
IF OBJECTPROPERTY(OBJECT_ID(N'lab.ListaPrecios'), 'TableTemporalType') = 2
    ALTER TABLE lab.ListaPrecios SET (SYSTEM_VERSIONING = OFF);          -- para poder re-ejecutar el script
DROP TABLE IF EXISTS lab.ListaPrecios, lab.ListaPreciosHistorial;

CREATE TABLE lab.ListaPrecios (
    ProductoID INT           NOT NULL PRIMARY KEY,
    Precio     DECIMAL(10,2) NOT NULL,
    ValidoDesde DATETIME2 GENERATED ALWAYS AS ROW START NOT NULL,        -- las llena SQL Server
    ValidoHasta DATETIME2 GENERATED ALWAYS AS ROW END   NOT NULL,
    PERIOD FOR SYSTEM_TIME (ValidoDesde, ValidoHasta)
) WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = lab.ListaPreciosHistorial));

INSERT INTO lab.ListaPrecios (ProductoID, Precio)
SELECT ProductoID, Precio FROM Productos;

UPDATE lab.ListaPrecios SET Precio = Precio * 1.10 WHERE ProductoID = 1; -- 1.er cambio
WAITFOR DELAY '00:00:01';                                                -- (para que las versiones tengan horas distintas)
UPDATE lab.ListaPrecios SET Precio = Precio - 5    WHERE ProductoID = 1; -- 2.º cambio

SELECT ProductoID, Precio, ValidoDesde, ValidoHasta
FROM lab.ListaPrecios FOR SYSTEM_TIME ALL                                -- actual + historial
WHERE ProductoID = 1
ORDER BY ValidoDesde;
GO


/* ************************************************************************
   PARTE 3 · LIMPIEZA (comenta esta parte si quieres conservar los objetos)
   ************************************************************************ */
IF OBJECTPROPERTY(OBJECT_ID(N'lab.ListaPrecios'), 'TableTemporalType') = 2
    ALTER TABLE lab.ListaPrecios SET (SYSTEM_VERSIONING = OFF);          -- sin esto no se puede borrar
DROP TABLE     IF EXISTS lab.ListaPrecios, lab.ListaPreciosHistorial;
DROP PROCEDURE IF EXISTS lab.usp_ReporteEjecutivo, lab.usp_ReservarStock;
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'lab'))
    DROP SCHEMA IF EXISTS lab;
GO

/* ------------------------------------------------------------------------
   Para pensar:
   1) Ejecuta el reporte para @Mes = 2 de 2024 y compara con el Ej. 100.
      ¿Qué cambia en las secciones "del año" si eliges un mes anterior?
      (pista: la base #V nunca mira más allá de @Fin)
   2) En RS 3 quita OPTION (MAXRECURSION 31) y genera un año entero de días.
      ¿Qué error da? (pista: Ej. 81)
   3) En "Lineas" quita el ROWS BETWEEN … del WINDOW. ¿Qué devuelve ahora
      LAST_VALUE? (pista: Ej. 92)
   4) En RS 5 cambia RANK por ROW_NUMBER. ¿Qué país pierde un producto?
      (pista: Ej. 91)
   5) En usp_ReservarStock separa la lógica en SELECT Stock … ; IF … ;
      UPDATE …. ¿Qué podría pasar con dos sesiones a la vez? (pista: Ej. 95)
   6) ¿Por qué el keyset de 2.3 escala mejor que OFFSET en la página 5 000?
      (pista: Ej. 96)
   ------------------------------------------------------------------------ */
