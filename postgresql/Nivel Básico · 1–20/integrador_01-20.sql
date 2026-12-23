/* ========================================================================
   Integrador · Nivel Básico · Ejercicios 1–20 · PostgreSQL
   ========================================================================

   Pregunta de negocio:
     "Quiero la ficha de los clientes Premium, Corporativos y VIP que se
      registraron en 2023 o 2024 y que NO son de Argentina: su nombre
      completo, cuántos días llevan como clientes, cuántos pedidos válidos
      hicieron, su pedido más grande, su ticket promedio, si compraron
      obras al óleo y en cuántas sucursales distintas compraron.
      Muéstrame los 15 con el pedido más grande."

   Regla del nivel: todo sale de UNA tabla principal (Clientes). Lo que
   vive en otras tablas se trae con subconsultas escalares (Ej. 13), que
   devuelven UN solo valor por cliente. Los JOIN llegan en el nivel Medio.

   Versión PostgreSQL de sqlserver/Nivel Básico · 1–20/integrador_01-20.sql.
   Lo que cambia respecto de T-SQL está marcado con "PG:":
     TOP 15                 -> LIMIT 15 (al final)
     DATEDIFF(day, a, b)    -> b - a   (restar dos DATE da días)
     ORDER BY … DESC        -> en PostgreSQL los NULL salen PRIMERO en DESC;
                               NULLS LAST los manda al final (como SQL Server)
   Los nombres sin comillas se guardan en minúsculas: NombreCompleto sale
   como nombrecompleto en el resultado.

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N:
     1  SELECT · ORDER BY             11  BETWEEN
     2  WHERE · ORDER BY DESC         12  IS NULL · COUNT(columna)
     3  TOP                           13  Subconsultas escalares
     4  Rango de fechas sargable      14  MIN · MAX · AVG · CAST
     5  WHERE con texto               15  CONCAT · alias
     6  LIKE con comodín %            16  Columnas calculadas
     7  LIKE '%texto%'                17  Rango de un mes
     8  Filtro combinado con fechas   18  AND
     9  DISTINCT                      19  <> · NOT
    10  IN                            20  DATEDIFF
   ======================================================================== */
-- Conéctate a la base musa (psql -d musa).

SELECT
    c.ClienteID,                                                         -- [Ej. 1]  SELECT de columnas concretas (no *)
    CONCAT(c.Nombre, ' ', c.Apellido)                AS NombreCompleto,  -- [Ej. 15] CONCAT + alias
    c.Email,
    c.Ciudad,
    c.FechaRegistro,
    DATE '2024-12-31' - c.FechaRegistro              AS DiasComoCliente, -- [Ej. 20] PG: DATE - DATE = días (DATEDIFF)

    -- ---------- Pedidos del cliente (subconsultas escalares) ----------
    (SELECT COUNT(*)                                                     -- [Ej. 13] subconsulta escalar correlacionada:
       FROM Pedidos p                                                    --          se evalúa una vez por cliente
      WHERE p.ClienteID = c.ClienteID
        AND p.Estado <> 'Cancelado')                 AS PedidosValidos,  -- [Ej. 19] <>

    (SELECT COUNT(*)
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID
        AND p.Estado = 'Cancelado')                  AS PedidosCancelados, -- [Ej. 5] WHERE con texto. PG: aquí SÍ importan
                                                                           --         las mayúsculas ('cancelado' no coincide)

    (SELECT COUNT(*) - COUNT(p.Notas)                                    -- [Ej. 12] COUNT(*) cuenta filas, COUNT(columna) ignora NULL
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID)               AS PedidosSinNotas,

    (SELECT MAX(p.Total)                                                 -- [Ej. 14] MAX
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID
        AND p.Estado <> 'Cancelado')                 AS PedidoMasGrande,

    (SELECT CAST(AVG(p.Total) AS NUMERIC(10,2))                          -- [Ej. 14] AVG + CAST a 2 decimales
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID
        AND p.Estado <> 'Cancelado')                 AS TicketPromedio,

    (SELECT MIN(p.FechaPedido)                                           -- [Ej. 14] MIN también sirve con fechas
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID)               AS PrimerPedido,

    CAST((SELECT MAX(p.Total)                                            -- [Ej. 16] columna calculada: su récord vs el récord
            FROM Pedidos p                                               --          de TODA la tienda, en porcentaje
           WHERE p.ClienteID = c.ClienteID
             AND p.Estado <> 'Cancelado') * 100.0                        --          (100.0 evita la división entera)
         / (SELECT MAX(Total) FROM Pedidos)                              -- [Ej. 13] subconsulta NO correlacionada: un valor fijo
         AS NUMERIC(5,2))                            AS PctDelRecordTienda,

    (SELECT COUNT(*)
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID
        AND p.Estado = 'Completado'                                      -- [Ej. 18] AND: las dos condiciones a la vez
        AND p.Total > 2000)                          AS CompletadosMayoresA2000,

    (SELECT COUNT(*)
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID
        AND p.FechaPedido >= '2024-12-01'                                -- [Ej. 17] un mes completo: >= día 1 …
        AND p.FechaPedido <  '2025-01-01')           AS PedidosDic2024,  --          … y < día 1 del mes SIGUIENTE

    (SELECT COUNT(*)
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID
        AND p.FechaPedido >= '2024-01-01'                                -- [Ej. 8]  filtro combinado: cliente + rango de fechas
        AND p.FechaPedido <  '2024-10-01')           AS PedidosEneSep2024, --        (FechaPedido tiene hora: < día siguiente)

    (SELECT COUNT(DISTINCT p.SucursalID)                                 -- [Ej. 9]  DISTINCT: sucursales sin repetir
       FROM Pedidos p
      WHERE p.ClienteID = c.ClienteID)               AS SucursalesDistintas,

    -- ---------- Lo que compró (DetallePedidos / Productos) ----------
    (SELECT COUNT(*)
       FROM DetallePedidos d
      WHERE d.PedidoID IN (SELECT p.PedidoID                             -- [Ej. 10] IN también acepta una lista que sale
                             FROM Pedidos p                              --          de otra consulta
                            WHERE p.ClienteID = c.ClienteID)
        AND d.ProductoID IN (SELECT pr.ProductoID
                               FROM Productos pr
                              WHERE pr.NombreProducto LIKE '%Óleo%'))    -- [Ej. 7]  LIKE '%texto%' (PG: ILIKE ignora mayúsculas)
                                                     AS LineasAlOleo,

    (SELECT COUNT(*)
       FROM DetallePedidos d
      WHERE d.PedidoID IN (SELECT p.PedidoID
                             FROM Pedidos p
                            WHERE p.ClienteID = c.ClienteID)
        AND d.PrecioUnitario BETWEEN 50 AND 150)     AS LineasDe50a150   -- [Ej. 11] BETWEEN incluye ambos extremos

FROM Clientes c
WHERE c.FechaRegistro >= '2023-01-01'                                    -- [Ej. 4]  rango sargable (no YEAR(FechaRegistro)):
  AND c.FechaRegistro <  '2025-01-01'                                    --          puede usar un índice sobre la columna
  AND c.TipoClienteID IN (2, 3, 4)                                       -- [Ej. 10] IN: Premium, Corporativo, VIP
  AND NOT c.PaisID = 1                                                   -- [Ej. 19] NOT (equivale a c.PaisID <> 1)
  AND c.Email LIKE '%@%.com'                                             -- [Ej. 6]  LIKE con comodín %
  AND c.Activo                                                           -- [Ej. 2/18] WHERE + AND (PG: Activo es BOOLEAN)

ORDER BY PedidoMasGrande DESC NULLS LAST,                                -- [Ej. 2]  DESC: el más grande primero
         c.Apellido, c.Nombre                                            -- [Ej. 1/6] desempate alfabético
LIMIT 15;                                                                -- [Ej. 3]  PG: LIMIT en vez de TOP (corta DESPUÉS del ORDER BY)

/* ------------------------------------------------------------------------
   Para pensar:
   1) Quita el LIMIT 15 y el NULLS LAST. ¿Hay clientes con PedidoMasGrande
      = NULL? ¿Dónde los pone el ORDER BY … DESC? (pista: Ej. 12)
   2) Cambia el rango de FechaRegistro por EXTRACT(YEAR FROM c.FechaRegistro) IN (2023, 2024).
      ¿Da lo mismo? ¿Por qué el rango es mejor? (pista: Ej. 4)
   3) Cambia BETWEEN 50 AND 150 por > 50 AND < 150. ¿Cambia algún número?
      (pista: Ej. 11)
   4) PedidosEneSep2024 usa < '2024-10-01'. ¿Qué pasaría con <= '2024-09-30'
      si un pedido se hizo el 30/09 a las 15:00? (pista: Ej. 8 y 17)
   5) ¿Cuántas veces se lee la tabla Pedidos por cada cliente? En el nivel
      Medio verás cómo hacerlo en una sola pasada con JOIN + GROUP BY.
   6) Compara PrimerPedido con FechaRegistro del cliente 99. ¿Qué tiene de
      raro? (lo vuelves a ver en el Ej. 40)
   ------------------------------------------------------------------------ */
