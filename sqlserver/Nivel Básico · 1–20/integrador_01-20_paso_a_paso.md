# Integrador Básico (Ej. 1–20) · Cómo se construyó, paso a paso

> Script final: [`integrador_01-20.sql`](integrador_01-20.sql) · Versión PostgreSQL: `postgresql/Nivel Básico · 1–20/integrador_01-20.sql`

Esta guía no explica la consulta terminada: la **reconstruye**, como lo haría una persona frente al editor. Cada paso agrega una sola idea, la ejecutas, miras el resultado y recién entonces das el siguiente. Si te pierdes, vuelve al último paso que funcionaba.

## El mapa mental

```
PREGUNTA ─┬─ ¿De qué tabla sale cada fila?  ── Clientes (1 fila = 1 cliente)
          │
          ├─ ¿Qué filas quiero?  (WHERE) ───┬─ registrados 2023–2024 ....... rango de fechas  [4]
          │                                 ├─ Premium/Corporativo/VIP ..... IN             [10]
          │                                 ├─ fuera de Argentina .......... NOT / <>       [19]
          │                                 └─ email válido, activo ........ LIKE, AND      [6][18]
          │
          ├─ ¿Qué columnas muestro? (SELECT)┬─ de la propia fila .......... CONCAT, DATEDIFF [15][20]
          │                                 ├─ de OTRA tabla, 1 valor ...... subconsulta escalar [13]
          │                                 │    ├─ contar ................. COUNT(*), COUNT(col) [12]
          │                                 │    ├─ resumir ................ MIN, MAX, AVG, CAST [14]
          │                                 │    └─ filtrar dentro ......... =, <>, AND, rangos, BETWEEN, LIKE, IN [5][7][8][11][17][18]
          │                                 └─ calcular con lo anterior .... columna calculada [16]
          │
          └─ ¿En qué orden y cuántas? ───────── ORDER BY … DESC + TOP [2][3]
```

La regla del nivel: **sin JOIN**. Todo lo que no está en `Clientes` se trae con una subconsulta entre paréntesis que devuelve un solo valor por cliente.

---

## Antes de escribir código

### Paso 1 · Leer la pregunta y separarla en piezas
**Piensas:** "Me piden una ficha *por cliente*. Entonces cada fila del resultado es un cliente → la tabla principal es `Clientes`. Hay filtros (quiénes entran), datos de pedidos (cuánto compraron) y un orden (los 15 con el pedido más grande)."

Escribe la pregunta en tres columnas en un papel: **filtros**, **columnas**, **orden**. Ese papel es tu mapa.

### Paso 2 · Mirar la tabla antes de usarla
**Piensas:** "¿Qué columnas tiene `Clientes`? ¿Cómo se ven las fechas? ¿Activo es 1/0?"
```sql
SELECT TOP (5) * FROM Clientes;
```
**Concepto:** `SELECT *` sirve para **explorar**, nunca para la consulta final. · **[Ej. 1]**

---

## Construir el FROM y el WHERE (quiénes entran)

### Paso 3 · Columnas concretas
```sql
SELECT c.ClienteID, c.Nombre, c.Apellido, c.Email, c.Ciudad, c.FechaRegistro
FROM Clientes c;
```
**Piensas:** "Pongo alias `c` desde ya: cuando lleguen las subconsultas voy a necesitar distinguir `c.ClienteID` de `p.ClienteID`." · **[Ej. 1]**

### Paso 4 · Nombre completo en una columna
```sql
SELECT c.ClienteID,
       CONCAT(c.Nombre, ' ', c.Apellido) AS NombreCompleto,
       c.Email, c.Ciudad, c.FechaRegistro
FROM Clientes c;
```
**Concepto:** `CONCAT` ignora los NULL (con `+` un NULL anula todo) y `AS` le pone nombre a la columna. · **[Ej. 15]**

### Paso 5 · Primer filtro: registrados en 2023 o 2024
```sql
WHERE c.FechaRegistro >= '2023-01-01'
  AND c.FechaRegistro <  '2025-01-01'
```
**Piensas:** "¿`YEAR(FechaRegistro) IN (2023, 2024)`? Da lo mismo, pero envuelve la columna en una función y el motor ya no puede usar un índice. Mejor un rango: `>=` el primer día y `<` el primer día de lo que NO quiero." · **[Ej. 4]** (sargabilidad)

Ejecuta y cuenta filas. Ese número es tu referencia: cada filtro nuevo debería bajarlo.

### Paso 6 · Solo Premium, Corporativo y VIP
```sql
  AND c.TipoClienteID IN (2, 3, 4)
```
**Concepto:** `IN (lista)` en vez de tres `OR`. · **[Ej. 10]**

### Paso 7 · Fuera de Argentina
```sql
  AND NOT c.PaisID = 1          -- es lo mismo que c.PaisID <> 1
```
**Concepto:** negar una condición. · **[Ej. 19]**

### Paso 8 · Email con forma válida y cliente activo
```sql
  AND c.Email LIKE '%@%.com'
  AND c.Activo = 1
```
**Concepto:** `%` = "cualquier cosa, incluso nada". Cada `AND` agrega una condición que TODAS las filas deben cumplir. · **[Ej. 6] [Ej. 2] [Ej. 18]**

✅ **Checkpoint:** el WHERE está completo y deja **12 clientes**. Ya sabes *quiénes* entran; desde aquí solo agregas columnas y el número de filas no debe cambiar.

---

## Agregar columnas (qué se muestra de cada uno)

### Paso 9 · Días como cliente
```sql
DATEDIFF(day, c.FechaRegistro, '2024-12-31') AS DiasComoCliente,
```
**Piensas:** "DATEDIFF(unidad, desde, hasta). El orden importa: al revés da negativo." · **[Ej. 20]**

### Paso 10 · La primera subconsulta escalar: cuántos pedidos válidos
**Piensas:** "Los pedidos están en OTRA tabla. Sin JOIN, ¿cómo traigo un número por cliente? Con una consulta entre paréntesis que devuelva UN valor y que *mire* al cliente de afuera."
```sql
(SELECT COUNT(*)
   FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID          -- ← esto la "correlaciona" con la fila de afuera
    AND p.Estado <> 'Cancelado') AS PedidosValidos,
```
**Concepto:** subconsulta escalar correlacionada: se evalúa una vez por cada cliente. · **[Ej. 13] [Ej. 19]**

> 🧠 Este es el **patrón** del nivel. Todas las columnas que siguen son copias de este molde: cambias la función (`COUNT`, `MAX`, `AVG`…) y el filtro de adentro.

### Paso 11 · Copiar el molde: pedidos cancelados
```sql
(SELECT COUNT(*) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID
    AND p.Estado = 'Cancelado') AS PedidosCancelados,
```
**Concepto:** comparar texto exacto (`'Cancelado'`, sin s). · **[Ej. 5]**

### Paso 12 · Pedidos sin notas
```sql
(SELECT COUNT(*) - COUNT(p.Notas) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID) AS PedidosSinNotas,
```
**Piensas:** "`COUNT(*)` cuenta filas; `COUNT(Notas)` solo las que NO son NULL. La resta = los NULL." · **[Ej. 12]**

### Paso 13 · El pedido más grande y el ticket promedio
```sql
(SELECT MAX(p.Total) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID AND p.Estado <> 'Cancelado') AS PedidoMasGrande,
(SELECT CAST(AVG(p.Total) AS DECIMAL(10,2)) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID AND p.Estado <> 'Cancelado') AS TicketPromedio,
```
**Concepto:** agregados (muchas filas → un valor). `CAST(… AS DECIMAL(10,2))` deja 2 decimales (ROUND redondea pero sigue mostrando 6). · **[Ej. 14]**

### Paso 14 · Fecha del primer pedido
```sql
(SELECT MIN(p.FechaPedido) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID) AS PrimerPedido,
```
**Piensas:** "MIN también funciona con fechas: la más antigua." Al ejecutar, compara con `FechaRegistro`: algunos compraron *antes* de registrarse. Anótalo, es un hallazgo de calidad de datos. · **[Ej. 14]** (y adelanto del **Ej. 40**)

### Paso 15 · Una columna calculada a partir de dos subconsultas
```sql
CAST((SELECT MAX(p.Total) FROM Pedidos p
       WHERE p.ClienteID = c.ClienteID AND p.Estado <> 'Cancelado') * 100.0
     / (SELECT MAX(Total) FROM Pedidos)              -- ← NO correlacionada: un valor fijo
     AS DECIMAL(5,2)) AS PctDelRecordTienda,
```
**Piensas:** "Su récord dividido por el récord de toda la tienda. Multiplico por `100.0` (no `100`) para que no haga división entera." · **[Ej. 16] [Ej. 13]**

### Paso 16 · Dos condiciones a la vez dentro de la subconsulta
```sql
(SELECT COUNT(*) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID
    AND p.Estado = 'Completado'
    AND p.Total > 2000) AS CompletadosMayoresA2000,
```
**Concepto:** `AND` — deben cumplirse todas. · **[Ej. 18]**

### Paso 17 · Rangos de fechas dentro de la subconsulta
```sql
(SELECT COUNT(*) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID
    AND p.FechaPedido >= '2024-12-01' AND p.FechaPedido < '2025-01-01') AS PedidosDic2024,
(SELECT COUNT(*) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID
    AND p.FechaPedido >= '2024-01-01' AND p.FechaPedido < '2024-10-01') AS PedidosEneSep2024,
```
**Piensas:** "`FechaPedido` tiene HORA. Si escribo `<= '2024-09-30'` pierdo lo del 30 después de las 00:00. Siempre: `<` el día siguiente." · **[Ej. 17] [Ej. 8]**

### Paso 18 · Sin repetir: en cuántas sucursales compró
```sql
(SELECT COUNT(DISTINCT p.SucursalID) FROM Pedidos p
  WHERE p.ClienteID = c.ClienteID) AS SucursalesDistintas,
```
**Concepto:** `DISTINCT` dentro de `COUNT`. · **[Ej. 9]**

### Paso 19 · Llegar a los productos sin JOIN: IN con subconsulta
**Piensas:** "Las líneas están en `DetallePedidos`, que no tiene `ClienteID`. Pero sí `PedidoID`… entonces: *líneas cuyo pedido está EN la lista de pedidos de este cliente*."
```sql
(SELECT COUNT(*) FROM DetallePedidos d
  WHERE d.PedidoID   IN (SELECT p.PedidoID FROM Pedidos p WHERE p.ClienteID = c.ClienteID)
    AND d.ProductoID IN (SELECT pr.ProductoID FROM Productos pr
                          WHERE pr.NombreProducto LIKE '%Óleo%')) AS LineasAlOleo,
(SELECT COUNT(*) FROM DetallePedidos d
  WHERE d.PedidoID IN (SELECT p.PedidoID FROM Pedidos p WHERE p.ClienteID = c.ClienteID)
    AND d.PrecioUnitario BETWEEN 50 AND 150) AS LineasDe50a150
```
**Concepto:** `IN` acepta una lista que sale de otra consulta; `LIKE '%texto%'` busca en cualquier posición; `BETWEEN` incluye los extremos. · **[Ej. 10] [Ej. 7] [Ej. 11]**

> Ojo: esta última columna **no lleva coma** al final: es la última del SELECT.

---

## Cerrar: orden y corte

### Paso 20 · ORDER BY y TOP
```sql
SELECT TOP 15
       …
ORDER BY PedidoMasGrande DESC, c.Apellido, c.Nombre;
```
**Piensas:** "TOP corta *después* de ordenar, así que el ORDER BY decide quién entra a los 15. Desempato por apellido y nombre para que el resultado sea siempre el mismo. Puedo ordenar por el alias `PedidoMasGrande` porque ORDER BY se evalúa después del SELECT." · **[Ej. 2] [Ej. 3]**

✅ **Resultado:** 12 clientes (son menos de 15 porque los filtros dejan solo 12). Compara con [`integrador_01-20.sql`](integrador_01-20.sql).

---

## Lo que tu cabeza debería quedarse

1. **Primero el grano** (qué es una fila), luego **quiénes** (WHERE), luego **qué muestro** (SELECT), al final **orden y corte**.
2. Escribe el WHERE completo y verifica el conteo **antes** de agregar columnas.
3. Una subconsulta escalar es un molde: `(SELECT <agregado> FROM <otra tabla> WHERE <enlace con la fila de afuera> AND <filtro>)`.
4. Fechas: siempre `>= inicio AND < día siguiente`.
5. `COUNT(*)` ≠ `COUNT(columna)`; `100.0` ≠ `100`; `LIKE` con `%` donde haga falta.

**Orden real de ejecución** (por qué funciona el alias en ORDER BY y no en WHERE):
`FROM → WHERE → SELECT (subconsultas y alias) → ORDER BY → TOP`

**En PostgreSQL** cambian 3 cosas: `TOP 15` → `LIMIT 15` al final; `DATEDIFF(day, a, b)` → `b - a`; y en `ORDER BY … DESC` los NULL salen primero, por eso se agrega `NULLS LAST`.
