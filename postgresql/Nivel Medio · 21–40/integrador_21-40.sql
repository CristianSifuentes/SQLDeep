/* ========================================================================
   Integrador · Nivel Medio · Ejercicios 21–40 · PostgreSQL
   ========================================================================

   Pregunta de negocio:
     "Dame el reporte 2024 por categoría (sin cancelados y sin contar la
      Sucursal Palermo): pedidos, unidades, importe, cuánto vino de
      clientes Corporativos/VIP, cuántas líneas se cobraron a un precio
      distinto al de hoy, cuántas se compraron fuera del país del cliente,
      cuántos vendedores participaron, y cuántos productos de la categoría
      están sobre el precio promedio y cuántos no se vendieron en el
      último trimestre. Solo categorías con
      al menos 5 pedidos, de la que más vende a la que menos."

   La consulta parte del DETALLE (una fila = una línea vendida) y une todo
   lo demás alrededor. Ojo: en este grano un pedido aparece tantas veces
   como líneas tenga; por eso se usa COUNT(DISTINCT …) para contar pedidos
   y se suma Cantidad × PrecioUnitario en vez de Pedidos.Total.

   Versión PostgreSQL de sqlserver/Nivel Medio · 21–40/integrador_21-40.sql.
   Lo que cambia respecto de T-SQL está marcado con "PG:":
     TOP (8)                -> LIMIT 8 (al final)
     MONTH(x)               -> EXTRACT(MONTH FROM x)
     DATEDIFF(day, a, b)    -> b::date - a::date
     AVG de enteros         -> en PostgreSQL devuelve NUMERIC con decimales
                               (en SQL Server AVG de INT trunca a entero)

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N:
    21  INNER JOIN de 3+ tablas       31  JOIN de 4 tablas (importe)
    22  JOIN con Categorias           32  YEAR · MONTH
    23  JOIN con Empleados            33  CASE (clasificar)
    24  Filtrar por nombre con <>     34  Subconsulta escalar (promedio)
    25  GROUP BY · COUNT              35  Columna calculada (subtotal)
    26  JOIN + GROUP BY               36  La misma tabla dos veces
    27  JOIN encadenado (país)        37  LEFT JOIN + COUNT(columna)
    28  HAVING                        38  AVG por tipo de cliente
    29  LEFT JOIN + IS NULL           39  Comparar columnas de 2 tablas
    30  SUM · GROUP BY · TOP          40  MIN · DATEDIFF · GROUP BY
   ======================================================================== */
-- Conéctate a la base musa (psql -d musa).

SELECT
    ca.NombreCategoria                                    AS Categoria,

    COUNT(*)                                              AS Lineas,          -- [Ej. 25] COUNT(*) = filas del grupo
    COUNT(DISTINCT pe.PedidoID)                           AS Pedidos,         --          pero un pedido tiene varias líneas
    COUNT(DISTINCT pr.ProductoID)                         AS ProductosVendidos,
    SUM(d.Cantidad)                                       AS Unidades,        -- [Ej. 30] SUM de cantidades

    SUM(d.Cantidad * d.PrecioUnitario)                    AS Importe,         -- [Ej. 31/35] subtotal = Cantidad × PrecioUnitario
    CAST(AVG(d.Cantidad * d.PrecioUnitario)
         AS NUMERIC(10,2))                                AS PromedioPorLinea,

    SUM(CASE WHEN tc.NombreTipo IN ('Corporativo', 'VIP')                     -- [Ej. 33/38] CASE dentro de SUM: "agregación
             THEN d.Cantidad * d.PrecioUnitario ELSE 0 END) AS ImporteCorpVip, --          condicional" por tipo de cliente
    CAST(AVG(CASE WHEN tc.NombreTipo = 'Regular'                              -- [Ej. 38] AVG ignora los NULL: el CASE sin ELSE
                  THEN d.Cantidad * d.PrecioUnitario END)                     --          deja fuera a los que no son Regular
         AS NUMERIC(10,2))                                AS LineaPromedioRegular,

    SUM(CASE WHEN d.PrecioUnitario <> pr.Precio                               -- [Ej. 39] precio cobrado (Detalle) vs precio
             THEN 1 ELSE 0 END)                           AS LineasPrecioDistinto, --       de hoy (Productos)
    SUM((pr.Precio - d.PrecioUnitario) * d.Cantidad)      AS DiferenciaVsPrecioHoy,

    SUM(CASE WHEN pc.PaisID <> ps.PaisID                                      -- [Ej. 36] Paises dos veces: el del cliente (pc)
             THEN 1 ELSE 0 END)                           AS LineasEnElExtranjero, --       y el de la sucursal (ps)
    COUNT(DISTINCT ps.NombrePais)                         AS PaisesDeVenta,   -- [Ej. 27] Sucursal -> Pais (JOIN encadenado)

    COUNT(DISTINCT e.EmpleadoID)                          AS Vendedores,      -- [Ej. 23] quién atendió (Empleados)
    COUNT(DISTINCT CASE WHEN e.Cargo LIKE 'Vendedor%'
                        THEN e.EmpleadoID END)            AS VendedoresDeCargo, -- [Ej. 37] COUNT(columna) no cuenta los NULL del CASE

    SUM(CASE WHEN pr.Precio < 50    THEN d.Cantidad ELSE 0 END) AS UnidEconomico, -- [Ej. 33] los mismos tramos del ejercicio:
    SUM(CASE WHEN pr.Precio <= 300
              AND pr.Precio >= 50   THEN d.Cantidad ELSE 0 END) AS UnidMedio,     --          < 50 | 50 a 300 | > 300
    SUM(CASE WHEN pr.Precio > 300   THEN d.Cantidad ELSE 0 END) AS UnidPremium,

    EXTRACT(MONTH FROM MIN(pe.FechaPedido))               AS PrimerMes,       -- [Ej. 32] PG: EXTRACT(MONTH FROM …) = MONTH()
    EXTRACT(MONTH FROM MAX(pe.FechaPedido))               AS UltimoMes,

    CAST(AVG(pe.FechaPedido::date - c.FechaRegistro)
         AS NUMERIC(10,1))                                AS DiasRegistroACompra, -- [Ej. 40] PG: fecha - fecha = días; si
    MIN(pe.FechaPedido::date - c.FechaRegistro)           AS MinDiasRegistroACompra, -- sale negativo: compras ANTES del registro

    (SELECT COUNT(*)                                                          -- [Ej. 34] subconsulta escalar en el WHERE:
       FROM Productos x                                                       --          productos de la categoría que
      WHERE x.CategoriaID = ca.CategoriaID                                    --          cuestan más que el promedio de
        AND x.Precio > (SELECT AVG(Precio) FROM Productos)) AS ProductosSobrePromedio, -- toda la tienda

    (SELECT COUNT(*)                                                          -- [Ej. 29] anti-join: LEFT JOIN + IS NULL
       FROM Productos x
       LEFT JOIN (DetallePedidos dx                                           --   el paréntesis une primero detalle+pedido
                  INNER JOIN Pedidos px                                       --   (ya filtrado al 4.º trimestre 2024, sin
                          ON px.PedidoID = dx.PedidoID                        --   cancelados) y LUEGO lo cuelga del
                         AND px.FechaPedido >= '2024-10-01'                   --   producto con LEFT JOIN
                         AND px.FechaPedido <  '2025-01-01'
                         AND px.Estado <> 'Cancelado')
              ON dx.ProductoID = x.ProductoID
      WHERE x.CategoriaID = ca.CategoriaID
        AND dx.DetalleID IS NULL)                         AS SinVentasT4_2024,

    CASE                                                                      -- [Ej. 33] CASE sobre un agregado
        WHEN SUM(d.Cantidad * d.PrecioUnitario) >= 30000 THEN 'Estrella'
        WHEN SUM(d.Cantidad * d.PrecioUnitario) >= 10000 THEN 'Sólida'
        ELSE 'A impulsar'
    END                                                   AS Clasificacion

FROM DetallePedidos d
INNER JOIN Pedidos pe       ON pe.PedidoID      = d.PedidoID                  -- [Ej. 21/35] detalle -> pedido
INNER JOIN Productos pr     ON pr.ProductoID    = d.ProductoID                -- [Ej. 22] producto …
INNER JOIN Categorias ca    ON ca.CategoriaID   = pr.CategoriaID              --          … y su categoría
INNER JOIN Clientes c       ON c.ClienteID      = pe.ClienteID                -- [Ej. 21] cliente
INNER JOIN TiposCliente tc  ON tc.TipoClienteID = c.TipoClienteID             -- [Ej. 38] tipo de cliente
INNER JOIN Paises pc        ON pc.PaisID        = c.PaisID                    -- [Ej. 36] Paises, alias 1: país del CLIENTE
INNER JOIN Sucursales s     ON s.SucursalID     = pe.SucursalID               -- [Ej. 26] sucursal
INNER JOIN Paises ps        ON ps.PaisID        = s.PaisID                    -- [Ej. 27/36] Paises, alias 2: país de la SUCURSAL
INNER JOIN Empleados e      ON e.EmpleadoID     = pe.EmpleadoID               -- [Ej. 23] empleado que atendió

WHERE pe.FechaPedido >= '2024-01-01'                                          -- [Ej. 32] 2024 con rango sargable
  AND pe.FechaPedido <  '2025-01-01'                                          --          (no YEAR(pe.FechaPedido) = 2024)
  AND pe.Estado <> 'Cancelado'
  AND s.NombreSucursal <> 'Sucursal Palermo'                                  -- [Ej. 24] filtrar por NOMBRE, no por ID

GROUP BY ca.CategoriaID, ca.NombreCategoria                                   -- [Ej. 25/26] todo lo que no es agregado

HAVING COUNT(DISTINCT pe.PedidoID) >= 5                                       -- [Ej. 28] HAVING filtra GRUPOS

ORDER BY Importe DESC                                                         -- [Ej. 26/30] de mayor a menor
LIMIT 8;                                                                      -- [Ej. 30] PG: LIMIT en vez de TOP

/* ------------------------------------------------------------------------
   Para pensar:
   1) Cambia COUNT(DISTINCT pe.PedidoID) por COUNT(pe.PedidoID). ¿Por qué
      ahora da lo mismo que Lineas? (pista: el grano es la línea)
   2) Reemplaza SUM(d.Cantidad * d.PrecioUnitario) por SUM(pe.Total). ¿Por
      qué el número se infla? (pista: Ej. 35)
   3) En SinVentasT4_2024, saca el filtro de fechas del ON y ponlo en
      el WHERE. ¿Qué pasa con el conteo? (pista: Ej. 29)
   4) MinDiasRegistroACompra es negativo: ¿qué dice eso de los datos?
      (pista: Ej. 40)
   5) Mueve "COUNT(DISTINCT pe.PedidoID) >= 5" del HAVING al WHERE. ¿Qué
      error da y por qué? (pista: Ej. 28)
   6) Cambia 'Sucursal Palermo' por 'sucursal palermo'. En SQL Server da lo
      mismo; en PostgreSQL no. ¿Por qué? (pista: collation / ILIKE)
   ------------------------------------------------------------------------ */
