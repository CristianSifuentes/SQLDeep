# Integrador Avanzado (Ej. 41–60) · Cómo se construyó, paso a paso

> Script final: [`integrador_41-60.sql`](integrador_41-60.sql) · Versión PostgreSQL: `postgresql/Nivel Avanzado · 41–60/integrador_41-60.sql`

Aquí la consulta es demasiado grande para escribirla "de corrido". La técnica es **dividir y conquistar con CTE**: cada CTE responde UNA pregunta por sucursal y devuelve una tabla chica con `SucursalID` como llave. Al final, una CTE "Ficha" las junta y el SELECT final agrega los subtotales.

> 🧠 Trabaja cada CTE como si fuera una consulta suelta: escríbela, pruébala con `SELECT * FROM <cte>` y recién después pasa a la siguiente.

## El mapa mental

```
                         WITH
                          │
            ┌──────── Validos (pedidos sin cancelar) ───────────────────── [41]
            │             │
   ┌────────┼─────────────┼──────────────┬──────────────┬───────────────┐
   │        │             │              │              │               │
VentasPorAnio  Estados   Mensual ─► Serie ─► UltimoMes  Frecuencia   PedidoTop
 PIVOT SUM   PIVOT COUNT   SUM OVER / LAG / AVG ROWS     LEAD        ROW_NUMBER
  [55]        [56]         [44][45][47]  ROW_NUMBER[42]   [46]          [42]
   │
Ranking: RANK · DENSE_RANK · NTILE · SUM() OVER () · AVG() OVER ()  [43][48][49][41]

Retenidos (INTERSECT)[52]  Perdidos (EXCEPT)[53]  PinturaSinLibros (EXISTS/NOT EXISTS)[50][51]
ConteoContactos (UNION ALL vs UNION)[54]
            │
            ▼
          Ficha  ── JOIN de todas por SucursalID + CROSS APPLY TOP 2 + STRING_AGG [59][60]
            │
            ▼
   SELECT final ── GROUP BY GROUPING SETS ((país, sucursal), (país), ())  [57][58]
                    GROUPING() para etiquetar, GROUPING_ID para el nivel
```

---

## La base

### Paso 1 · Decidir el resultado final antes de empezar
**Piensas:** "Una fila por sucursal, con subtotal por país y total general. Todo lo demás son *columnas* de esa fila. Entonces cada pieza que calcule tiene que terminar en una tabla con `SucursalID` + sus columnas."

### Paso 2 · CTE base: pedidos válidos
```sql
WITH Validos AS (
    SELECT p.PedidoID, p.ClienteID, p.SucursalID, p.FechaPedido, p.Total
    FROM Pedidos p
    WHERE p.Estado <> 'Cancelado'
)
SELECT * FROM Validos;
```
**Piensas:** "Escribo el filtro de cancelados UNA vez y lo reutilizo en todas las piezas." · **[Ej. 41]**

---

## Piezas de "una fila por sucursal"

### Paso 3 · Ventas 2023 y 2024 en columnas (PIVOT con SUM)
```sql
VentasPorAnio AS (
    SELECT pv.SucursalID, ISNULL(pv.[2023], 0) AS Ventas2023, ISNULL(pv.[2024], 0) AS Ventas2024
    FROM (SELECT v.SucursalID, YEAR(v.FechaPedido) AS Anio, v.Total FROM Validos v) AS src
    PIVOT (SUM(Total) FOR Anio IN ([2023], [2024])) AS pv
)
```
**Piensas:** "PIVOT necesita una subconsulta con SOLO tres cosas: la fila (`SucursalID`), lo que se vuelve columna (`Anio`) y el valor (`Total`). Si dejo otra columna, la usa para agrupar y me rompe el resultado." · **[Ej. 55]**

### Paso 4 · Pedidos por estado (PIVOT con COUNT)
```sql
Estados AS (
    SELECT pv.SucursalID, pv.[Completado], pv.[Enviado], pv.[En proceso], pv.[Cancelado]
    FROM (SELECT p.SucursalID, p.Estado, p.PedidoID FROM Pedidos p
          WHERE p.FechaPedido >= '2024-01-01' AND p.FechaPedido < '2025-01-01') AS src
    PIVOT (COUNT(PedidoID) FOR Estado IN ([Completado], [Enviado], [En proceso], [Cancelado])) AS pv
)
```
**Piensas:** "Aquí uso `Pedidos`, no `Validos`: quiero ver también los cancelados." · **[Ej. 56]**

### Paso 5 · Ranking general con RANK
```sql
Ranking AS (
    SELECT va.SucursalID, va.Ventas2023, va.Ventas2024,
           RANK() OVER (ORDER BY va.Ventas2024 DESC) AS PuestoGeneral
    FROM VentasPorAnio va
    INNER JOIN Sucursales s ON s.SucursalID = va.SucursalID
)
```
**Concepto:** función de ventana: calcula sobre un conjunto de filas **sin agruparlas**. · **[Ej. 43]**

### Paso 6 · Ranking dentro de su país con DENSE_RANK
```sql
           DENSE_RANK() OVER (PARTITION BY s.PaisID ORDER BY va.Ventas2024 DESC) AS PuestoEnSuPais,
```
**Piensas:** "`PARTITION BY` = reinicia la cuenta en cada país. RANK deja huecos tras un empate (1,1,3); DENSE_RANK no (1,1,2); ROW_NUMBER nunca empata (1,2,3)." · **[Ej. 43]**

### Paso 7 · Cuartiles con NTILE
```sql
           NTILE(4) OVER (ORDER BY va.Ventas2024 DESC) AS Cuartil,
```
· **[Ej. 49]**

### Paso 8 · Porcentaje del total y "sobre el promedio"
```sql
           CAST(va.Ventas2024 * 100.0 / SUM(va.Ventas2024) OVER () AS DECIMAL(5,2)) AS PctDelTotal,
           CASE WHEN va.Ventas2024 > AVG(va.Ventas2024) OVER () THEN 'Sí' ELSE 'No' END AS SobrePromedio
```
**Piensas:** "`OVER ()` vacío = la ventana es TODO el resultado. Así tengo el total general al lado de cada fila sin un GROUP BY." · **[Ej. 48] [Ej. 41]**

✅ **Checkpoint:** `SELECT * FROM Ranking` — 20 sucursales, `PctDelTotal` suma 100.

---

## Piezas de series en el tiempo

### Paso 9 · Ventas por sucursal y mes
```sql
Mensual AS (
    SELECT v.SucursalID, MONTH(v.FechaPedido) AS Mes, SUM(v.Total) AS VentasMes
    FROM Validos v
    WHERE v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01'
    GROUP BY v.SucursalID, MONTH(v.FechaPedido)
)
```
**Piensas:** "Primero agrupo a mes; las ventanas se aplican encima de esta tabla ya resumida."

### Paso 10 · Acumulado (running total)
```sql
Serie AS (
    SELECT m.*,
           SUM(m.VentasMes) OVER (PARTITION BY m.SucursalID ORDER BY m.Mes
                                  ROWS UNBOUNDED PRECEDING) AS Acumulado
    FROM Mensual m
)
```
**Concepto:** con `ORDER BY` dentro del OVER, la suma va "corriendo" fila a fila. · **[Ej. 44]**

### Paso 11 · Mes anterior con LAG
```sql
           LAG(m.VentasMes) OVER (PARTITION BY m.SucursalID ORDER BY m.Mes) AS MesAnterior,
```
**Piensas:** "LAG = el valor de la fila anterior dentro de la partición. El primer mes no tiene anterior → NULL." · **[Ej. 45]**

### Paso 12 · Promedio móvil de 3 meses
```sql
           AVG(m.VentasMes) OVER (PARTITION BY m.SucursalID ORDER BY m.Mes
                                  ROWS BETWEEN 2 PRECEDING AND CURRENT ROW) AS PromMovil3,
```
**Concepto:** el **marco** de la ventana: esta fila y las 2 anteriores. · **[Ej. 47]**

### Paso 13 · Quedarse con el último mes: ROW_NUMBER descendente
```sql
           ROW_NUMBER() OVER (PARTITION BY m.SucursalID ORDER BY m.Mes DESC) AS rn
…
UltimoMes AS (
    SELECT s.*, CAST((s.VentasMes - s.MesAnterior) * 100.0 / NULLIF(s.MesAnterior, 0) AS DECIMAL(8,2)) AS VariacionPct
    FROM Serie s WHERE s.rn = 1
)
```
**Piensas:** "No puedo filtrar `WHERE ROW_NUMBER() = 1` en la misma consulta (las ventanas se calculan después del WHERE). Por eso lo calculo en una CTE y filtro en la siguiente. `NULLIF(x, 0)` evita dividir por cero." · **[Ej. 42] [Ej. 45]**

### Paso 14 · Cada cuántos días llega un pedido (LEAD)
```sql
Frecuencia AS (
    SELECT x.SucursalID, AVG(DATEDIFF(day, x.FechaPedido, x.Siguiente) * 1.0) AS DiasEntrePedidos
    FROM (SELECT v.SucursalID, v.FechaPedido,
                 LEAD(v.FechaPedido) OVER (PARTITION BY v.SucursalID ORDER BY v.FechaPedido) AS Siguiente
          FROM Validos v WHERE …2024…) AS x
    WHERE x.Siguiente IS NOT NULL
    GROUP BY x.SucursalID
)
```
**Concepto:** LEAD = fila siguiente; ventana dentro de una subconsulta y agregado afuera. · **[Ej. 46]**

### Paso 15 · El pedido más caro (uno por grupo)
```sql
PedidoTop AS (
    SELECT x.SucursalID, x.PedidoID AS PedidoMasCaro, x.Total AS TotalMasCaro
    FROM (SELECT v.*, ROW_NUMBER() OVER (PARTITION BY v.SucursalID ORDER BY v.Total DESC, v.PedidoID) AS rn
          FROM Validos v WHERE …2024…) AS x
    WHERE x.rn = 1
)
```
**Concepto:** el patrón "top 1 por grupo". El `PedidoID` en el ORDER BY desempata. · **[Ej. 42]**

---

## Piezas de conjuntos y existencia

### Paso 16 · Clientes que repitieron (INTERSECT) y que se perdieron (EXCEPT)
```sql
Retenidos AS (
    SELECT SucursalID, COUNT(*) AS Retenidos
    FROM (SELECT SucursalID, ClienteID FROM Validos WHERE …2023…
          INTERSECT
          SELECT SucursalID, ClienteID FROM Validos WHERE …2024…) AS i
    GROUP BY SucursalID
),
Perdidos AS ( … mismo molde con EXCEPT … )
```
**Piensas:** "Pienso en conjuntos de parejas (sucursal, cliente): los que están en los dos años (∩) y los de 2023 menos los de 2024 (−). Las operaciones de conjunto ya quitan duplicados." · **[Ej. 52] [Ej. 53]**

### Paso 17 · Compraron Pintura y nunca Libros (EXISTS / NOT EXISTS)
```sql
(SELECT COUNT(*) FROM Clientes c
  WHERE EXISTS     (SELECT 1 FROM Validos v JOIN … WHERE v.ClienteID = c.ClienteID
                      AND v.SucursalID = s.SucursalID AND ca.NombreCategoria = 'Pintura')
    AND NOT EXISTS (SELECT 1 FROM Validos v JOIN … WHERE v.ClienteID = c.ClienteID
                      AND ca.NombreCategoria = 'Libros de Arte'))
```
**Piensas:** "EXISTS solo pregunta *¿hay al menos una fila?* — por eso `SELECT 1`. Es más seguro que `NOT IN` cuando hay NULL." · **[Ej. 50] [Ej. 51]**

### Paso 18 · Lista de contactos: UNION ALL vs UNION
```sql
Contactos AS (
    SELECT v.SucursalID, c.Email FROM Validos v JOIN Clientes c ON … WHERE …2024…
    UNION ALL
    SELECT e.SucursalID, e.Email FROM Empleados e
),
ConteoContactos AS (
    SELECT SucursalID, COUNT(*) AS ContactosUnionAll, COUNT(DISTINCT Email) AS ContactosUnion
    FROM Contactos GROUP BY SucursalID
)
```
**Piensas:** "UNION ALL pega todo (un cliente con 3 pedidos aparece 3 veces); UNION quitaría los duplicados. Muestro las dos cifras para *ver* la diferencia." · **[Ej. 54]**

---

## Juntar y presentar

### Paso 19 · La Ficha: JOIN de todas las piezas + CROSS APPLY
```sql
Ficha AS (
    SELECT ps.NombrePais AS Pais, s.NombreSucursal AS Sucursal, r.*, es.*, um.*, …
    FROM Ranking r
    JOIN Sucursales s ON … JOIN Paises ps ON …
    LEFT JOIN Estados es ON es.SucursalID = r.SucursalID
    LEFT JOIN UltimoMes um ON …   -- LEFT: una sucursal puede no tener dato en alguna pieza
    …
    CROSS APPLY (
        SELECT STRING_AGG(CONCAT(t.NombreProducto, ' (', t.Unidades, ')'), ', ')
               WITHIN GROUP (ORDER BY t.Unidades DESC, t.NombreProducto) AS Top2Productos
        FROM (SELECT TOP (2) pr.NombreProducto, SUM(d.Cantidad) AS Unidades
              FROM Validos v JOIN DetallePedidos d … JOIN Productos pr …
              WHERE v.SucursalID = r.SucursalID       -- ← ve la fila de afuera
              GROUP BY pr.NombreProducto
              ORDER BY Unidades DESC, pr.NombreProducto) AS t
    ) AS top2
)
```
**Piensas:** "Todas las piezas tienen `SucursalID`, así que se juntan como piezas de Lego. Para el top 2 por sucursal necesito una subconsulta que *vea* la sucursal de afuera y use TOP: eso es CROSS APPLY. STRING_AGG convierte esas 2 filas en un texto." · **[Ej. 59] [Ej. 60]**

### Paso 20 · Subtotales por país y total general
```sql
SELECT CASE WHEN GROUPING(f.Pais) = 1 THEN '== TOTAL GENERAL ==' ELSE f.Pais END AS Pais,
       CASE WHEN GROUPING(f.Pais) = 1 THEN ''
            WHEN GROUPING(f.Sucursal) = 1 THEN '-- subtotal ' + f.Pais
            ELSE f.Sucursal END AS Sucursal,
       GROUPING_ID(f.Pais, f.Sucursal) AS Nivel,              -- 0 sucursal · 1 país · 3 total
       SUM(f.Ventas2024) AS Ventas2024, …,
       CASE WHEN GROUPING_ID(f.Pais, f.Sucursal) = 0 THEN MAX(f.PuestoGeneral) END AS PuestoGeneral, …
FROM Ficha f
GROUP BY GROUPING SETS ((f.Pais, f.Sucursal), (f.Pais), ())   -- = ROLLUP (f.Pais, f.Sucursal)
ORDER BY GROUPING(f.Pais), f.Pais, GROUPING(f.Sucursal), SUM(f.Ventas2024) DESC;
```
**Piensas:** "Tres agrupamientos en una sola consulta. `GROUPING(col) = 1` me dice que esa columna está 'resumida' en esa fila → la uso para escribir 'subtotal' o 'TOTAL'. Las columnas que no se pueden sumar (puesto, último mes) las dejo vacías en los subtotales." · **[Ej. 57] [Ej. 58]**

✅ **Resultado:** 32 filas = 20 sucursales + 11 subtotales de país + 1 total. Compara con [`integrador_41-60.sql`](integrador_41-60.sql).

---

## Lo que tu cabeza debería quedarse

1. **Una CTE = una pregunta.** Pruébala sola antes de seguir.
2. Todas las piezas terminan con la **misma llave** (`SucursalID`) para poder juntarlas.
3. Ventanas: `PARTITION BY` = por grupo; `ORDER BY` = secuencia; `ROWS BETWEEN` = marco; `OVER ()` = todo.
4. No se puede filtrar una ventana en el mismo nivel: calcúlala en una CTE y filtra en la siguiente.
5. Conjuntos (`INTERSECT`, `EXCEPT`, `UNION`) piensan en filas completas; `EXISTS` pregunta "¿hay alguna?".
6. `GROUPING SETS` / `ROLLUP` = varios GROUP BY en uno; `GROUPING()` dice qué fila es subtotal.

**En PostgreSQL:** PIVOT → `SUM(…) FILTER (WHERE …)`; CROSS APPLY → `CROSS JOIN LATERAL`; `TOP` → `LIMIT`; `STRING_AGG(x, ', ' ORDER BY …)`; `GROUPING_ID(a,b)` → `GROUPING(a,b)`; `+` para texto → `||`.
