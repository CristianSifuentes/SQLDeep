/* ========================================================================
   Ejemplo integrador · Ejercicios 1–40
   ========================================================================

   Pregunta de negocio:
     "Dame la ficha 2024 de las sucursales de Sudamérica y Centroamérica:
      cuánto vendieron, a cuántos clientes, cuántos pedidos vinieron de
      clientes de OTRO país, el ticket promedio, qué parte del total del año
      representan, y cuántos de sus empleados no vendieron nada.
      Quiero ver las 10 que más vendieron."


      "Dame la ficha 2024 de las sucursales de sudamerica y centro america"
      "Cuanto vendieron"

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N.
   ======================================================================== */
USE Musa;
GO

SELECT TOP 10                                                            -- [Ej. 4]  TOP (corta DESPUÉS de ordenar)
    CONCAT(s.NombreSucursal, ' (', ps.CodigoPais, ')')  AS Sucursal,     -- [Ej. 15] CONCAT + alias
    ps.NombrePais                                       AS PaisSucursal,

    COUNT(*)                                            AS FilasDelJoin, -- [Ej. 12] COUNT(*) cuenta filas, aunque sean NULL…
    COUNT(p.PedidoID)                                   AS Pedidos,      -- [Ej. 37] …COUNT(columna) ignora los NULL
    COUNT(DISTINCT p.ClienteID)                         AS Clientes,     -- [Ej. 9]  DISTINCT

    SUM(CASE WHEN pc.PaisID <> ps.PaisID                                 -- [Ej. 36] Paises dos veces (cliente vs sucursal)
             THEN 1 ELSE 0 END)                         AS PedidosDeExtranjeros,  -- [Ej. 33] CASE

    SUM(p.Total)                                        AS Ventas,       -- [Ej. 26] SUM
    CAST(AVG(p.Total) AS DECIMAL(12,2))                 AS TicketPromedio, -- [Ej. 14/38] AVG + CAST
    MIN(p.Total)                                        AS PedidoMin,    -- [Ej. 14] MIN
    MAX(p.Total)                                        AS PedidoMax,    -- [Ej. 14] MAX

    CAST(SUM(p.Total) * 100.0 /                                          -- [Ej. 16] columna calculada (100.0 evita división entera)
         (SELECT SUM(Total)                                              -- [Ej. 13/34] subconsulta escalar: UN solo número
            FROM Pedidos
           WHERE FechaPedido >= '2024-01-01'
             AND FechaPedido <  '2025-01-01'
             AND Estado <> 'Cancelado')
         AS DECIMAL(5,2))                               AS PctDelAnio,

    DATEDIFF(day, MIN(p.FechaPedido), MAX(p.FechaPedido)) AS DiasActiva, -- [Ej. 20/40] DATEDIFF sobre MIN/MAX
    MONTH(MAX(p.FechaPedido))                           AS UltimoMesConVenta, -- [Ej. 32] MONTH

    (SELECT COUNT(*)                                                     -- [Ej. 29] anti-join: LEFT JOIN + IS NULL en el WHERE
       FROM Empleados e
       LEFT JOIN Pedidos pe
              ON pe.EmpleadoID = e.EmpleadoID
             AND pe.FechaPedido >= '2024-01-01'
             AND pe.FechaPedido <  '2025-01-01'
      WHERE e.SucursalID = s.SucursalID                                  --   (correlacionada con la sucursal de afuera:
        AND pe.PedidoID IS NULL)                        AS EmpleadosSinVentas, --  adelanto del nivel avanzado)

    CASE                                                                 -- [Ej. 33] CASE con varios tramos
        WHEN MAX(p.FechaPedido) IS NULL         THEN 'Sin ventas'        -- [Ej. 12] IS NULL
        WHEN COUNT(p.PedidoID) BETWEEN 1 AND 3  THEN 'Baja'              -- [Ej. 10] BETWEEN
        WHEN COUNT(p.PedidoID) BETWEEN 4 AND 6  THEN 'Media'
        ELSE 'Alta'
    END                                                 AS Actividad

FROM Sucursales s
INNER JOIN Paises ps                                                     -- [Ej. 21] INNER JOIN: toda sucursal tiene país
        ON ps.PaisID = s.PaisID                                          --          ON = llave con llave
LEFT JOIN Pedidos p                                                      -- [Ej. 37] LEFT JOIN: conserva sucursales sin pedidos
       ON p.SucursalID = s.SucursalID
      AND p.FechaPedido >= '2024-01-01'                                  -- [Ej. 1/18/32] rango sargable: >= inicio, < inicio siguiente
      AND p.FechaPedido <  '2025-01-01'                                  --   OJO: en un LEFT JOIN estos filtros van en el ON;
      AND p.Estado <> 'Cancelado'                                        -- [Ej. 19/27] <> (y es 'Cancelado', sin s)
LEFT JOIN Clientes c                                                     --   si los pusieras en el WHERE, las sucursales sin
       ON c.ClienteID = p.ClienteID                                      --   pedidos desaparecerían (se volvería INNER JOIN)
LEFT JOIN Paises pc                                                      -- [Ej. 36] misma tabla, otro alias
       ON pc.PaisID = c.PaisID

WHERE s.Activo = 1                                                       -- [Ej. 2]  WHERE
  AND ps.Continente LIKE 'América%'                                      -- [Ej. 6/8] LIKE con comodín
  AND ps.Continente <> 'América del Norte'                               -- [Ej. 19] <>
  AND ps.CodigoPais NOT IN ('VE')                                        -- [Ej. 11/19] IN / NOT
  AND s.NombreSucursal IS NOT NULL                                       -- [Ej. 17] AND (varias condiciones)

GROUP BY s.SucursalID, s.NombreSucursal, ps.CodigoPais, ps.NombrePais, ps.PaisID  -- [Ej. 25] GROUP BY: todo lo que no es agregado

HAVING SUM(p.Total) IS NULL                                              -- [Ej. 28] HAVING filtra GRUPOS (después de agrupar)
    OR SUM(p.Total) >= 5000

ORDER BY Ventas DESC;                                                    -- [Ej. 2/30] ORDER BY DESC (decide qué entra al TOP)

/* ------------------------------------------------------------------------
   Para pensar:
   1) ¿Por qué FilasDelJoin y Pedidos dan números distintos en una sucursal
      sin ventas? (pista: Ej. 12 y 37)
   2) Mueve "p.Estado <> 'Cancelado'" del ON al WHERE y vuelve a ejecutar.
      ¿Qué sucursales desaparecen y por qué? (pista: Ej. 29)
   3) Cambia ORDER BY Ventas DESC por ORDER BY Sucursal. ¿Siguen saliendo
      las mismas 10? (pista: Ej. 40)
   4) Quita el TOP 10. ¿Aparece alguna sucursal con Actividad = 'Sin ventas'?
      ¿En qué lugar del orden quedan los NULL con ORDER BY … DESC?
   ------------------------------------------------------------------------ */
