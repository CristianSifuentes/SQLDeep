# Integrador Medio (Ej. 21–40) · Cómo se construyó, paso a paso

> Script final: [`integrador_21-40.sql`](integrador_21-40.sql) · Versión PostgreSQL: `postgresql/Nivel Medio · 21–40/integrador_21-40.sql`

En el nivel Básico cada dato de otra tabla costaba una subconsulta. Aquí aprendes a **unir las tablas una vez** (JOIN) y **resumir** (GROUP BY). La consulta crece de adentro hacia afuera: primero las filas sueltas, después los JOIN uno por uno, después el GROUP BY, y al final los filtros sobre grupos.

## El mapa mental

```
PREGUNTA: "reporte 2024 por categoría"
   │
   ├─ 1) GRANO DE ENTRADA ─── ¿de dónde sale cada fila antes de agrupar?
   │        └─ DetallePedidos (1 fila = 1 línea vendida) ......... la tabla más "fina"
   │
   ├─ 2) JOINS (colgar información a cada línea) ─────────────────────────────
   │        ├─ Pedidos ............ fecha, estado, cliente, sucursal [21][35]
   │        ├─ Productos → Categorias ..................................... [22]
   │        ├─ Sucursales → Paises (ps) ............................ [26][27]
   │        ├─ Clientes → Paises (pc)   ← la MISMA tabla, otro alias ...... [36]
   │        ├─ Clientes → TiposCliente ......................................[38]
   │        └─ Empleados ....................................................[23]
   │
   ├─ 3) WHERE (filas) ─── 2024 · sin cancelados · sin Palermo ...... [24][32]
   │
   ├─ 4) GROUP BY categoría ── todo lo demás se vuelve agregado ...... [25][26]
   │        ├─ COUNT(*) vs COUNT(DISTINCT) .............................. [25][37]
   │        ├─ SUM(Cantidad × PrecioUnitario) ...................... [30][31][35]
   │        ├─ SUM(CASE …) = agregación condicional ................ [33][36][38][39]
   │        ├─ MONTH(MIN/MAX), AVG(DATEDIFF) ........................ [32][40]
   │        └─ subconsultas escalares por categoría ................ [29][34]
   │
   ├─ 5) HAVING (grupos) ─── al menos 5 pedidos ............................ [28]
   └─ 6) ORDER BY + TOP ................................................... [30]
```

---

## Elegir el grano

### Paso 1 · ¿Qué es una fila antes de agrupar?
**Piensas:** "Quiero unidades, importe y productos por categoría. Esos datos viven en las **líneas** (`DetallePedidos`), no en los pedidos. Si parto de `Pedidos`, no llego a la categoría. Parto de la tabla más detallada y subo."

> 🧠 Regla: empieza por la tabla con **más filas** que necesites; las demás se "cuelgan" de ella con JOIN.

### Paso 2 · Ver las líneas y calcular el subtotal
```sql
SELECT d.PedidoID, d.ProductoID, d.Cantidad, d.PrecioUnitario,
       d.Cantidad * d.PrecioUnitario AS Subtotal
FROM DetallePedidos d;
```
**Concepto:** columna calculada por línea. · **[Ej. 35]**

---

## Colgar tablas con JOIN (una por paso, ejecutando cada vez)

### Paso 3 · El pedido de cada línea, y filtrar 2024 sin cancelados
```sql
FROM DetallePedidos d
INNER JOIN Pedidos pe ON pe.PedidoID = d.PedidoID
WHERE pe.FechaPedido >= '2024-01-01'
  AND pe.FechaPedido <  '2025-01-01'
  AND pe.Estado <> 'Cancelado'
```
**Piensas:** "`ON` = llave con llave. Filtro por rango, no por `YEAR()`." · **[Ej. 21] [Ej. 32]**

### Paso 4 · Producto y categoría
```sql
INNER JOIN Productos pr  ON pr.ProductoID  = d.ProductoID
INNER JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID
```
**Concepto:** JOIN encadenado: línea → producto → categoría. · **[Ej. 22]**

✅ **Checkpoint:** cuenta las filas. El número NO debe cambiar al agregar estos JOIN (cada línea tiene exactamente un producto y una categoría). Si cambia, un JOIN está mal.

### Paso 5 · Sucursal, y sacar Palermo por nombre
```sql
INNER JOIN Sucursales s ON s.SucursalID = pe.SucursalID
…
  AND s.NombreSucursal <> 'Sucursal Palermo'
```
**Piensas:** "El enunciado pide filtrar por el nombre, no por el ID: el ID podría cambiar entre bases." · **[Ej. 24] [Ej. 26]**

### Paso 6 · País de la sucursal
```sql
INNER JOIN Paises ps ON ps.PaisID = s.PaisID
```
**Concepto:** JOIN encadenado pedido → sucursal → país. · **[Ej. 27]**

### Paso 7 · Cliente, su país (Paises otra vez) y su tipo
```sql
INNER JOIN Clientes c       ON c.ClienteID      = pe.ClienteID
INNER JOIN TiposCliente tc  ON tc.TipoClienteID = c.TipoClienteID
INNER JOIN Paises pc        ON pc.PaisID        = c.PaisID
```
**Piensas:** "Necesito DOS países: el de la sucursal y el del cliente. Es la misma tabla unida dos veces; los alias `ps` y `pc` las distinguen." · **[Ej. 36] [Ej. 38]**

### Paso 8 · El empleado que atendió
```sql
INNER JOIN Empleados e ON e.EmpleadoID = pe.EmpleadoID
```
· **[Ej. 23]**

✅ **Checkpoint:** 9 tablas unidas, mismo número de filas que en el Paso 4 (menos las de Palermo). Ahora cada línea "sabe" todo sobre sí misma.

---

## Agrupar

### Paso 9 · GROUP BY y los primeros agregados
```sql
SELECT ca.NombreCategoria AS Categoria,
       COUNT(*)                         AS Lineas,
       SUM(d.Cantidad)                  AS Unidades,
       SUM(d.Cantidad * d.PrecioUnitario) AS Importe
FROM … 
GROUP BY ca.CategoriaID, ca.NombreCategoria
```
**Piensas:** "Desde que pongo GROUP BY, en el SELECT solo puede haber (a) lo que está en el GROUP BY o (b) agregados." · **[Ej. 25] [Ej. 26] [Ej. 30] [Ej. 31]**

### Paso 10 · La trampa del grano: contar pedidos
```sql
       COUNT(DISTINCT pe.PedidoID)   AS Pedidos,
       COUNT(DISTINCT pr.ProductoID) AS ProductosVendidos,
```
**Piensas:** "Un pedido con 3 líneas aparece 3 veces. `COUNT(pe.PedidoID)` me daría lo mismo que `Lineas`. Necesito `DISTINCT`. Por la misma razón NO puedo usar `SUM(pe.Total)`: lo sumaría 3 veces." · **[Ej. 25] [Ej. 35]**

> 🧠 Cada vez que unas una tabla "padre" a una "hija" y agrupes, pregúntate: *¿este valor se repite por cada hija?*

### Paso 11 · Agregación condicional: CASE dentro de SUM
```sql
SUM(CASE WHEN tc.NombreTipo IN ('Corporativo', 'VIP')
         THEN d.Cantidad * d.PrecioUnitario ELSE 0 END)        AS ImporteCorpVip,
CAST(AVG(CASE WHEN tc.NombreTipo = 'Regular'
              THEN d.Cantidad * d.PrecioUnitario END)          -- sin ELSE → NULL → AVG lo ignora
     AS DECIMAL(10,2))                                         AS LineaPromedioRegular,
```
**Piensas:** "Quiero un número para *una parte* del grupo sin hacer otra consulta: el CASE decide qué filas suman." · **[Ej. 33] [Ej. 38]**

### Paso 12 · Comparar el país del cliente con el de la sucursal
```sql
SUM(CASE WHEN pc.PaisID <> ps.PaisID THEN 1 ELSE 0 END) AS LineasEnElExtranjero,
COUNT(DISTINCT ps.NombrePais)                           AS PaisesDeVenta,
```
· **[Ej. 36] [Ej. 27]**

### Paso 13 · Vendedores: COUNT(DISTINCT) y COUNT de un CASE
```sql
COUNT(DISTINCT e.EmpleadoID)                                    AS Vendedores,
COUNT(DISTINCT CASE WHEN e.Cargo LIKE 'Vendedor%' THEN e.EmpleadoID END) AS VendedoresDeCargo,
```
**Concepto:** `COUNT(columna)` no cuenta los NULL que deja el CASE sin ELSE. · **[Ej. 23] [Ej. 37]**

### Paso 14 · Precio cobrado vs precio de hoy (columnas de tablas distintas)
```sql
SUM(CASE WHEN d.PrecioUnitario <> pr.Precio THEN 1 ELSE 0 END) AS LineasPrecioDistinto,
SUM((pr.Precio - d.PrecioUnitario) * d.Cantidad)               AS DiferenciaVsPrecioHoy,
```
**Piensas:** "`DetallePedidos.PrecioUnitario` es el precio al momento de la venta; `Productos.Precio` es el de hoy. Comparo una columna de cada tabla en la misma fila." · **[Ej. 39]**

### Paso 15 · Clasificar por tramos con CASE
```sql
SUM(CASE WHEN pr.Precio < 50 THEN d.Cantidad ELSE 0 END)                    AS UnidEconomico,
SUM(CASE WHEN pr.Precio >= 50 AND pr.Precio <= 300 THEN d.Cantidad ELSE 0 END) AS UnidMedio,
SUM(CASE WHEN pr.Precio > 300 THEN d.Cantidad ELSE 0 END)                   AS UnidPremium,
```
· **[Ej. 33]**

### Paso 16 · Fechas: MONTH sobre agregados y DATEDIFF promedio
```sql
MONTH(MIN(pe.FechaPedido))                          AS PrimerMes,
MONTH(MAX(pe.FechaPedido))                          AS UltimoMes,
AVG(DATEDIFF(day, c.FechaRegistro, pe.FechaPedido)) AS DiasRegistroACompra,
MIN(DATEDIFF(day, c.FechaRegistro, pe.FechaPedido)) AS MinDiasRegistroACompra,
```
**Piensas:** "Si el mínimo sale negativo, hay compras anteriores al registro: lo raro del Ej. 40." · **[Ej. 32] [Ej. 40]**

---

## Datos que no salen de las filas agrupadas

### Paso 17 · Subconsulta escalar con un promedio adentro
```sql
(SELECT COUNT(*) FROM Productos x
  WHERE x.CategoriaID = ca.CategoriaID                       -- se enlaza con el grupo
    AND x.Precio > (SELECT AVG(Precio) FROM Productos))      -- promedio de TODA la tienda
  AS ProductosSobrePromedio,
```
**Piensas:** "No puedo meter una subconsulta dentro de `SUM(…)`, pero sí como columna aparte, enlazada con la columna del GROUP BY." · **[Ej. 34]**

### Paso 18 · Anti-join: productos sin ventas en el último trimestre
```sql
(SELECT COUNT(*)
   FROM Productos x
   LEFT JOIN (DetallePedidos dx
              INNER JOIN Pedidos px ON px.PedidoID = dx.PedidoID
                                   AND px.FechaPedido >= '2024-10-01'
                                   AND px.FechaPedido <  '2025-01-01'
                                   AND px.Estado <> 'Cancelado')
          ON dx.ProductoID = x.ProductoID
  WHERE x.CategoriaID = ca.CategoriaID
    AND dx.DetalleID IS NULL) AS SinVentasT4_2024,
```
**Piensas:** "`LEFT JOIN` conserva todos los productos; los que no encontraron pareja quedan con NULL → `IS NULL` los atrapa. Los filtros del lado derecho van en el `ON`; si los pongo en el WHERE, el LEFT JOIN se convierte en INNER y el conteo da 0." · **[Ej. 29]**

### Paso 19 · CASE sobre el total del grupo
```sql
CASE WHEN SUM(d.Cantidad * d.PrecioUnitario) >= 30000 THEN 'Estrella'
     WHEN SUM(d.Cantidad * d.PrecioUnitario) >= 10000 THEN 'Sólida'
     ELSE 'A impulsar' END AS Clasificacion
```
· **[Ej. 33]**

---

## Filtrar grupos y ordenar

### Paso 20 · HAVING, ORDER BY y TOP
```sql
GROUP BY ca.CategoriaID, ca.NombreCategoria
HAVING COUNT(DISTINCT pe.PedidoID) >= 5
ORDER BY Importe DESC;
-- y TOP (8) al inicio del SELECT
```
**Piensas:** "WHERE filtra **filas** antes de agrupar; HAVING filtra **grupos** después. Si escribo el COUNT en el WHERE da error: el grupo todavía no existe." · **[Ej. 28] [Ej. 30]**

✅ **Resultado:** 8 categorías, Pintura primero. Compara con [`integrador_21-40.sql`](integrador_21-40.sql).

---

## Lo que tu cabeza debería quedarse

1. **Grano primero:** parte de la tabla más detallada que necesites.
2. **Un JOIN por paso** y verifica que el número de filas no se dispare.
3. Al agrupar, todo lo que no está en el GROUP BY va dentro de un agregado.
4. **Grano ≠ pedido:** usa `COUNT(DISTINCT …)` y suma el detalle, no `Pedidos.Total`.
5. `SUM(CASE …)` es la navaja suiza: varios subtotales en una sola pasada.
6. LEFT JOIN: filtros del lado derecho en el `ON`, `IS NULL` en el WHERE.

**Orden de ejecución:** `FROM/JOIN → WHERE → GROUP BY → HAVING → SELECT → ORDER BY → TOP`

**En PostgreSQL:** `TOP` → `LIMIT`, `MONTH(x)` → `EXTRACT(MONTH FROM x)`, `DATEDIFF(day,a,b)` → `b::date - a::date`, y las comparaciones de texto distinguen mayúsculas.
