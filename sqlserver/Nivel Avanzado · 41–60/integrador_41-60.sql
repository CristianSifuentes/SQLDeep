/* ========================================================================
   Integrador · Nivel Avanzado · Ejercicios 41–60
   ========================================================================

   Pregunta de negocio:
     "Arma el tablero 2024 de sucursales (sin cancelados). Por cada una:
      ventas 2023 vs 2024, cuántos pedidos tuvo en cada estado, su lugar en
      el ranking general y dentro de su país, su cuartil, qué % del total
      vende y si está sobre el promedio; cómo le fue en su último mes
      (acumulado, mes anterior, variación, promedio móvil), cada cuántos
      días recibe un pedido, su pedido más caro, clientes que repitieron
      y que se perdieron de 2023 a 2024, compradores de Pintura que nunca
      compraron Libros, su lista de contactos y sus 2 productos estrella.
      Agrega un subtotal por país y un total general."

   Cómo está armada: una cadena de CTE (WITH). Cada CTE resuelve UNA
   pregunta por sucursal y la consulta final las junta por SucursalID y
   agrega los subtotales con GROUPING SETS.

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N:
    41  CTE (WITH)                    51  EXISTS + NOT EXISTS
    42  ROW_NUMBER · PARTITION BY     52  INTERSECT
    43  RANK · DENSE_RANK             53  EXCEPT
    44  SUM() OVER (ORDER BY)         54  UNION vs UNION ALL
    45  LAG                           55  PIVOT (SUM)
    46  LEAD                          56  PIVOT (COUNT)
    47  AVG() OVER · ROWS BETWEEN     57  ROLLUP · GROUPING()
    48  SUM() OVER () · % del total   58  GROUPING SETS · GROUPING_ID
    49  NTILE                         59  CROSS APPLY · TOP por grupo
    50  EXISTS correlacionado         60  STRING_AGG
   ======================================================================== */
USE Musa;
GO

WITH
-- 1) Base: pedidos válidos (sin cancelados) ----------------------------- [Ej. 41] CTE = subconsulta con nombre
Validos AS (
    SELECT p.PedidoID, p.ClienteID, p.SucursalID, p.FechaPedido, p.Total
    FROM Pedidos p
    WHERE p.Estado <> 'Cancelado'
),

-- 2) Ventas 2023 y 2024 lado a lado ------------------------------------- [Ej. 55] PIVOT con SUM
VentasPorAnio AS (
    SELECT pv.SucursalID,
           ISNULL(pv.[2023], 0) AS Ventas2023,
           ISNULL(pv.[2024], 0) AS Ventas2024
    FROM (SELECT v.SucursalID, YEAR(v.FechaPedido) AS Anio, v.Total
          FROM Validos v) AS src
    PIVOT (SUM(Total) FOR Anio IN ([2023], [2024])) AS pv
),

-- 3) Pedidos 2024 por estado (aquí SÍ entran los cancelados) ------------- [Ej. 56] PIVOT con COUNT
Estados AS (
    SELECT pv.SucursalID, pv.[Completado], pv.[Enviado], pv.[En proceso], pv.[Cancelado]
    FROM (SELECT p.SucursalID, p.Estado, p.PedidoID
          FROM Pedidos p
          WHERE p.FechaPedido >= '2024-01-01' AND p.FechaPedido < '2025-01-01') AS src
    PIVOT (COUNT(PedidoID) FOR Estado IN ([Completado], [Enviado], [En proceso], [Cancelado])) AS pv
),

-- 4) Ranking, cuartil, % del total y "sobre el promedio" ----------------
Ranking AS (
    SELECT va.SucursalID,
           va.Ventas2023,
           va.Ventas2024,
           RANK()       OVER (ORDER BY va.Ventas2024 DESC)                AS PuestoGeneral,  -- [Ej. 43] RANK: empates saltan números
           DENSE_RANK() OVER (PARTITION BY s.PaisID
                              ORDER BY va.Ventas2024 DESC)                AS PuestoEnSuPais, -- [Ej. 43] DENSE_RANK: sin huecos
           NTILE(4)     OVER (ORDER BY va.Ventas2024 DESC)                AS Cuartil,        -- [Ej. 49] NTILE: Q1 = las que más venden
           CAST(va.Ventas2024 * 100.0
                / SUM(va.Ventas2024) OVER () AS DECIMAL(5,2))             AS PctDelTotal,    -- [Ej. 48] OVER () = todas las filas
           CASE WHEN va.Ventas2024 > AVG(va.Ventas2024) OVER ()                              -- [Ej. 41] "sobre el promedio" (el Ej. 41
                THEN 'Sí' ELSE 'No' END                                   AS SobrePromedio   --          lo hace con una CTE + subconsulta)
    FROM VentasPorAnio va
    INNER JOIN Sucursales s ON s.SucursalID = va.SucursalID
),

-- 5) Serie mensual 2024 con funciones de ventana ------------------------
Mensual AS (
    SELECT v.SucursalID,
           MONTH(v.FechaPedido) AS Mes,
           SUM(v.Total)         AS VentasMes
    FROM Validos v
    WHERE v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01'
    GROUP BY v.SucursalID, MONTH(v.FechaPedido)
),
Serie AS (
    SELECT m.SucursalID, m.Mes, m.VentasMes,
           SUM(m.VentasMes) OVER (PARTITION BY m.SucursalID ORDER BY m.Mes
                                  ROWS UNBOUNDED PRECEDING)               AS Acumulado,       -- [Ej. 44] running total
           LAG(m.VentasMes) OVER (PARTITION BY m.SucursalID ORDER BY m.Mes) AS MesAnterior,  -- [Ej. 45] LAG = fila anterior
           AVG(m.VentasMes) OVER (PARTITION BY m.SucursalID ORDER BY m.Mes
                                  ROWS BETWEEN 2 PRECEDING AND CURRENT ROW) AS PromMovil3,   -- [Ej. 47] ventana de 3 filas
           ROW_NUMBER()     OVER (PARTITION BY m.SucursalID ORDER BY m.Mes DESC) AS rn       -- [Ej. 42] 1 = último mes con ventas
    FROM Mensual m
),
UltimoMes AS (
    SELECT s.SucursalID, s.Mes AS UltimoMes, s.VentasMes, s.Acumulado, s.MesAnterior,
           CAST((s.VentasMes - s.MesAnterior) * 100.0
                / NULLIF(s.MesAnterior, 0) AS DECIMAL(8,2))               AS VariacionPct,
           CAST(s.PromMovil3 AS DECIMAL(12,2))                            AS PromMovil3
    FROM Serie s
    WHERE s.rn = 1
),

-- 6) Cada cuántos días llega un pedido ---------------------------------- [Ej. 46] LEAD = fila siguiente
Frecuencia AS (
    SELECT x.SucursalID,
           AVG(DATEDIFF(day, x.FechaPedido, x.Siguiente) * 1.0) AS DiasEntrePedidos
    FROM (SELECT v.SucursalID, v.FechaPedido,
                 LEAD(v.FechaPedido) OVER (PARTITION BY v.SucursalID
                                           ORDER BY v.FechaPedido) AS Siguiente
          FROM Validos v
          WHERE v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01') AS x
    WHERE x.Siguiente IS NOT NULL
    GROUP BY x.SucursalID
),

-- 7) El pedido más caro de cada sucursal -------------------------------- [Ej. 42] ROW_NUMBER + PARTITION BY = 1 por grupo
PedidoTop AS (
    SELECT x.SucursalID, x.PedidoID AS PedidoMasCaro, x.Total AS TotalMasCaro
    FROM (SELECT v.SucursalID, v.PedidoID, v.Total,
                 ROW_NUMBER() OVER (PARTITION BY v.SucursalID
                                    ORDER BY v.Total DESC, v.PedidoID) AS rn
          FROM Validos v
          WHERE v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01') AS x
    WHERE x.rn = 1
),

-- 8) Clientes que repitieron y que se perdieron (operaciones de conjuntos)
Retenidos AS (                                                           -- [Ej. 52] INTERSECT: en 2023 Y en 2024
    SELECT SucursalID, COUNT(*) AS Retenidos
    FROM (SELECT SucursalID, ClienteID FROM Validos
           WHERE FechaPedido >= '2023-01-01' AND FechaPedido < '2024-01-01'
          INTERSECT
          SELECT SucursalID, ClienteID FROM Validos
           WHERE FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01') AS i
    GROUP BY SucursalID
),
Perdidos AS (                                                            -- [Ej. 53] EXCEPT: en 2023 pero NO en 2024
    SELECT SucursalID, COUNT(*) AS Perdidos
    FROM (SELECT SucursalID, ClienteID FROM Validos
           WHERE FechaPedido >= '2023-01-01' AND FechaPedido < '2024-01-01'
          EXCEPT
          SELECT SucursalID, ClienteID FROM Validos
           WHERE FechaPedido >= '2024-01-01' AND FechaPedido < '2025-01-01') AS e
    GROUP BY SucursalID
),

-- 9) Compraron Pintura aquí en 2024 y NUNCA compraron Libros de Arte ----
PinturaSinLibros AS (
    SELECT s.SucursalID,
           (SELECT COUNT(*)
              FROM Clientes c
             WHERE EXISTS (SELECT 1                                       -- [Ej. 50] EXISTS: ¿hay al menos una fila?
                             FROM Validos v
                             JOIN DetallePedidos d ON d.PedidoID   = v.PedidoID
                             JOIN Productos pr     ON pr.ProductoID = d.ProductoID
                             JOIN Categorias ca    ON ca.CategoriaID = pr.CategoriaID
                            WHERE v.ClienteID  = c.ClienteID              --   correlacionada con el cliente …
                              AND v.SucursalID = s.SucursalID             --   … y con la sucursal de afuera
                              AND v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01'
                              AND ca.NombreCategoria = 'Pintura')
               AND NOT EXISTS (SELECT 1                                   -- [Ej. 51] NOT EXISTS: no hay NINGUNA fila
                                 FROM Validos v
                                 JOIN DetallePedidos d ON d.PedidoID   = v.PedidoID
                                 JOIN Productos pr     ON pr.ProductoID = d.ProductoID
                                 JOIN Categorias ca    ON ca.CategoriaID = pr.CategoriaID
                                WHERE v.ClienteID = c.ClienteID
                                  AND ca.NombreCategoria = 'Libros de Arte')
           ) AS PinturaSinLibros
    FROM Sucursales s
),

-- 10) Contactos: clientes que compraron aquí en 2024 + empleados -------- [Ej. 54] UNION quita duplicados, UNION ALL no
Contactos AS (
    SELECT v.SucursalID, c.Email
    FROM Validos v
    JOIN Clientes c ON c.ClienteID = v.ClienteID
    WHERE v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01'
    UNION ALL
    SELECT e.SucursalID, e.Email
    FROM Empleados e
),
ConteoContactos AS (
    SELECT SucursalID,
           COUNT(*)              AS ContactosUnionAll,                   --   un cliente con 3 pedidos cuenta 3 veces …
           COUNT(DISTINCT Email) AS ContactosUnion                       --   … lo que haría UNION: 1 sola vez
    FROM Contactos
    GROUP BY SucursalID
),

-- 11) Ficha por sucursal: junta todo lo anterior ------------------------
Ficha AS (
    SELECT ps.NombrePais AS Pais,
           s.NombreSucursal AS Sucursal,
           r.Ventas2023, r.Ventas2024, r.PuestoGeneral, r.PuestoEnSuPais, r.Cuartil,
           r.PctDelTotal, r.SobrePromedio,
           es.[Completado], es.[Enviado], es.[En proceso], es.[Cancelado],
           um.UltimoMes, um.VentasMes, um.MesAnterior, um.VariacionPct, um.PromMovil3, um.Acumulado,
           CAST(f.DiasEntrePedidos AS DECIMAL(6,1)) AS DiasEntrePedidos,
           pt.PedidoMasCaro, pt.TotalMasCaro,
           ISNULL(rt.Retenidos, 0) AS Retenidos,
           ISNULL(pd.Perdidos, 0)  AS Perdidos,
           psl.PinturaSinLibros,
           cc.ContactosUnionAll, cc.ContactosUnion,
           top2.Top2Productos
    FROM Ranking r
    JOIN Sucursales s            ON s.SucursalID  = r.SucursalID
    JOIN Paises ps               ON ps.PaisID     = s.PaisID
    LEFT JOIN Estados es         ON es.SucursalID = r.SucursalID
    LEFT JOIN UltimoMes um       ON um.SucursalID = r.SucursalID
    LEFT JOIN Frecuencia f       ON f.SucursalID  = r.SucursalID
    LEFT JOIN PedidoTop pt       ON pt.SucursalID = r.SucursalID
    LEFT JOIN Retenidos rt       ON rt.SucursalID = r.SucursalID
    LEFT JOIN Perdidos pd        ON pd.SucursalID = r.SucursalID
    LEFT JOIN PinturaSinLibros psl ON psl.SucursalID = r.SucursalID
    LEFT JOIN ConteoContactos cc ON cc.SucursalID = r.SucursalID
    CROSS APPLY (                                                        -- [Ej. 59] CROSS APPLY: una subconsulta que
        SELECT STRING_AGG(CONCAT(t.NombreProducto, ' (', t.Unidades, ')'), ', ')  --       "ve" la fila de afuera (r.SucursalID)
               WITHIN GROUP (ORDER BY t.Unidades DESC, t.NombreProducto) AS Top2Productos -- [Ej. 60] STRING_AGG: N filas -> 1 texto
        FROM (SELECT TOP (2) pr.NombreProducto, SUM(d.Cantidad) AS Unidades   -- [Ej. 59] TOP por grupo
              FROM Validos v
              JOIN DetallePedidos d ON d.PedidoID    = v.PedidoID
              JOIN Productos pr     ON pr.ProductoID = d.ProductoID
              WHERE v.SucursalID = r.SucursalID
                AND v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01'
              GROUP BY pr.NombreProducto
              ORDER BY Unidades DESC, pr.NombreProducto) AS t
    ) AS top2
    WHERE r.Ventas2024 > 0
)

-- 12) Resultado: una fila por sucursal + subtotal por país + total ------
SELECT
    CASE WHEN GROUPING(f.Pais) = 1     THEN '== TOTAL GENERAL =='          -- [Ej. 57] GROUPING() = 1 en la fila "resumida"
         ELSE f.Pais END                                         AS Pais,
    CASE WHEN GROUPING(f.Pais) = 1     THEN ''
         WHEN GROUPING(f.Sucursal) = 1 THEN '-- subtotal ' + f.Pais
         ELSE f.Sucursal END                                     AS Sucursal,
    GROUPING_ID(f.Pais, f.Sucursal)                              AS Nivel,  -- [Ej. 58] 0 = sucursal, 1 = país, 3 = total
    SUM(f.Ventas2023)                                            AS Ventas2023,
    SUM(f.Ventas2024)                                            AS Ventas2024,
    SUM(f.PctDelTotal)                                           AS PctDelTotal,
    SUM(f.[Completado])                                          AS Completados,
    SUM(f.[Enviado])                                             AS Enviados,
    SUM(f.[En proceso])                                          AS EnProceso,
    SUM(f.[Cancelado])                                           AS Cancelados,
    SUM(f.Retenidos)                                             AS ClientesRetenidos,
    SUM(f.Perdidos)                                              AS ClientesPerdidos,
    SUM(f.PinturaSinLibros)                                      AS PinturaSinLibros,
    SUM(f.ContactosUnionAll)                                     AS ContactosUnionAll,
    SUM(f.ContactosUnion)                                        AS ContactosUnion,
    -- Lo que solo tiene sentido por sucursal se deja vacío en subtotales:
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.PuestoGeneral)    END AS PuestoGeneral,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.PuestoEnSuPais)   END AS PuestoEnSuPais,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.Cuartil)          END AS Cuartil,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.SobrePromedio)    END AS SobrePromedio,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.UltimoMes)        END AS UltimoMes,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.VentasMes)        END AS VentasUltimoMes,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.MesAnterior)      END AS MesAnterior,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.VariacionPct)     END AS VariacionPct,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.PromMovil3)       END AS PromMovil3,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.Acumulado)        END AS AcumuladoAnual,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.DiasEntrePedidos) END AS DiasEntrePedidos,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.PedidoMasCaro)    END AS PedidoMasCaro,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.TotalMasCaro)     END AS TotalMasCaro,
    CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.Top2Productos)    END AS Top2Productos
FROM Ficha f
GROUP BY GROUPING SETS ((f.Pais, f.Sucursal),                            -- [Ej. 58] varios agrupamientos en uno:
                        (f.Pais),                                        --          sucursal, país y total.
                        ())                                              -- [Ej. 57] = GROUP BY ROLLUP (f.Pais, f.Sucursal)
ORDER BY GROUPING(f.Pais), f.Pais,                                       -- el total al final, cada país junto
         GROUPING(f.Sucursal), SUM(f.Ventas2024) DESC;                   -- y su subtotal debajo de sus sucursales

/* ------------------------------------------------------------------------
   Para pensar:
   1) En Ranking cambia RANK por ROW_NUMBER. ¿Cambia algo? ¿Y si dos
      sucursales vendieran exactamente lo mismo? (pista: Ej. 43)
   2) En Serie quita "ROWS UNBOUNDED PRECEDING" del acumulado. Con ORDER BY
      la ventana por defecto es RANGE: ¿cuándo daría otro resultado?
      (pista: Ej. 44)
   3) VariacionPct es NULL en alguna sucursal. ¿Por qué? ¿Qué hace NULLIF
      ahí? (pista: Ej. 45)
   4) ContactosUnionAll vs ContactosUnion: ¿qué fila "sobra" en UNION ALL?
      (pista: Ej. 54)
   5) Cambia CROSS APPLY por OUTER APPLY. ¿Cuándo importaría la diferencia?
      (pista: Ej. 59)
   6) Reemplaza el GROUPING SETS por ROLLUP (f.Pais, f.Sucursal) y luego por
      CUBE (f.Pais, f.Sucursal). ¿Qué filas nuevas aparecen con CUBE?
      (pista: Ej. 57 y 58)
   ------------------------------------------------------------------------ */
