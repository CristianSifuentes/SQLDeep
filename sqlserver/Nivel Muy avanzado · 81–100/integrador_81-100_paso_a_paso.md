# Integrador Muy avanzado (Ej. 81–100) · Cómo se construyó, paso a paso

> Script final: [`integrador_81-100.sql`](integrador_81-100.sql) · Versión PostgreSQL: `postgresql/Nivel Muy avanzado · 81–100/integrador_81-100.sql`

Este nivel junta todo: es un **producto**, no un ejercicio. Un analista pide "el reporte del mes" y tú entregas un procedimiento `lab.usp_ReporteEjecutivo @Anio, @Mes` que valida, calcula una base una sola vez y devuelve 9 resultados + un JSON. Lo que no cabe en un reporte de lectura (concurrencia, restricciones, paginación, historial) va aparte, en la Parte 2 del script.

## El mapa mental

```
lab.usp_ReporteEjecutivo @Anio, @Mes, @Json OUTPUT
│
├─ 0. Validar ........................... THROW 50010 [100]
├─ 1. Límites del periodo ............... @Inicio/@Fin, rangos sargables [97]
├─ 2. Base única #V (hasta @Fin) ........ #temporal + índice
│
├─ RS1 KPIs ................ agregación condicional mes vs año anterior [93] · mediana [87] · clientes nuevos [100]
├─ RS2 Top 3 sucursales .... mes vs mes anterior [100]
├─ RS3 Día por día ......... CTE recursiva + MAXRECURSION [81]
├─ RS4 Sucursales .......... PERCENTILE_CONT [87] · STDEV + z-score [88] · empleado de otra sucursal [89]
├─ RS5 Estrella por país ... RANK con empates [91]
├─ RS6/RS7 Clientes ........ #RFM + NTILE [83] · Pareto [86] · gaps & islands [82]
│                            FIRST/LAST_VALUE [92] · churn [94]
├─ RS8 Canasta ............. self-join de pares + confianza [85]
├─ RS9 Cohortes ............ trimestres desde la 1.ª compra [84] · PIVOT dinámico [90]
└─ @Json ................... FOR JSON PATH anidado [98]

FUERA DEL REPORTE (Parte 2)
├─ OPENJSON: leer el JSON de vuelta ............ [98]
├─ OFFSET vs keyset ............................ [96]
├─ Sargable vs no sargable, mismas filas ....... [97]
├─ usp_ReservarStock: UPDATE atómico ........... [95]
├─ FK compuesta WITH NOCHECK + TRY…CATCH ....... [89]
└─ Tabla temporal versionada ................... [99]
```

---

## Diseñar antes de escribir

### Paso 1 · Decidir el contrato del procedimiento
**Piensas:** "Entrada: año y mes. Salida: varios resultados (uno por tema) y un JSON por parámetro OUTPUT para otra aplicación. Regla de oro: **nada del futuro** — si pido febrero, el reporte no puede ver marzo."
```sql
CREATE OR ALTER PROCEDURE lab.usp_ReporteEjecutivo
    @Anio INT, @Mes INT, @Json NVARCHAR(MAX) = NULL OUTPUT
AS
```
· **[Ej. 100]**

### Paso 2 · Validar primero, calcular después
```sql
IF @Anio IS NULL OR @Mes IS NULL OR @Mes NOT BETWEEN 1 AND 12 OR @Anio NOT BETWEEN 2000 AND 2100
    THROW 50010, N'Parámetros inválidos: …', 1;
```
**Piensas:** "Si el mes es 13, que falle rápido y con un mensaje claro, no con un error raro de fechas tres consultas después." · **[Ej. 100]**

### Paso 3 · Calcular los límites una sola vez (sargabilidad)
```sql
DECLARE @Inicio   DATE = DATEFROMPARTS(@Anio, @Mes, 1);
DECLARE @Fin      DATE = DATEADD(month, 1, @Inicio);
DECLARE @IniAnio  DATE = DATEFROMPARTS(@Anio, 1, 1);
DECLARE @IniPrev  DATE = DATEADD(month, -1, @Inicio);
DECLARE @InicioAA DATE = DATEADD(year, -1, @Inicio);
DECLARE @FinAA    DATE = DATEADD(year, -1, @Fin);
```
**Piensas:** "Nunca `YEAR(FechaPedido) = @Anio AND MONTH(…) = @Mes`: eso obliga a leer toda la tabla. Con `>= @Inicio AND < @Fin` el motor puede usar un índice." · **[Ej. 97]**

### Paso 4 · Una base para todos: #V
```sql
SELECT p.PedidoID, p.ClienteID, p.SucursalID, p.EmpleadoID, p.FechaPedido, p.Total
INTO #V FROM Pedidos p
WHERE p.Estado <> N'Cancelado' AND p.FechaPedido < @Fin;
CREATE CLUSTERED INDEX IX_V ON #V (FechaPedido, PedidoID);
```
**Piensas:** "9 resultados que leen lo mismo: filtro una vez, guardo en una #temporal con índice y todos leen de ahí." · **[Ej. 83]** (la #temporal como herramienta)

---

## Los resultados, uno por uno

### Paso 5 · KPIs: dos periodos en una sola pasada
```sql
SELECT @Pedidos   = SUM(CASE WHEN v.FechaPedido >= @Inicio THEN 1 ELSE 0 END),
       @PedidosAA = SUM(CASE WHEN v.FechaPedido >= @InicioAA AND v.FechaPedido < @FinAA THEN 1 ELSE 0 END),
       @Ventas    = ISNULL(SUM(CASE WHEN v.FechaPedido >= @Inicio THEN v.Total END), 0),
       @VentasAA  = ISNULL(SUM(CASE WHEN v.FechaPedido >= @InicioAA AND v.FechaPedido < @FinAA THEN v.Total END), 0),
       @Clientes  = COUNT(DISTINCT CASE WHEN v.FechaPedido >= @Inicio THEN v.ClienteID END)
FROM #V v;
```
**Piensas:** "Agregación condicional (Medio) aplicada a comparación interanual: cada CASE elige su periodo. Guardo en variables porque los reutilizo en el JSON." · **[Ej. 93]**

### Paso 6 · Mediana y clientes nuevos
```sql
SELECT TOP (1) @Mediana = PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY v.Total) OVER ()
FROM #V v WHERE v.FechaPedido >= @Inicio;

SELECT @Nuevos = COUNT(*) FROM (SELECT ClienteID FROM #V GROUP BY ClienteID
                                HAVING MIN(FechaPedido) >= @Inicio) n;
```
**Piensas:** "La mediana no se deja engañar por un pedido gigante como el promedio. 'Nuevo' = su primera compra de la vida cae en este mes: HAVING sobre el MIN." · **[Ej. 87] [Ej. 100]**

### Paso 7 · Top 3 sucursales del mes vs el mes anterior
```sql
SELECT TOP (3) s.NombreSucursal,
       SUM(CASE WHEN v.FechaPedido >= @Inicio THEN v.Total ELSE 0 END) AS VentasMes,
       SUM(CASE WHEN v.FechaPedido <  @Inicio THEN v.Total ELSE 0 END) AS VentasMesAnterior, …
FROM #V v JOIN Sucursales s ON … WHERE v.FechaPedido >= @IniPrev
GROUP BY s.NombreSucursal ORDER BY 2 DESC;
```
**Piensas:** "Filtro solo dos meses (`>= @IniPrev`) y separo con CASE. Lo guardo en una variable de tabla para el JSON." · **[Ej. 100]**

### Paso 8 · Día por día con una CTE recursiva
```sql
WITH Dias AS (
    SELECT @Inicio AS Dia                                   -- ancla
    UNION ALL
    SELECT DATEADD(day, 1, Dia) FROM Dias WHERE DATEADD(day, 1, Dia) < @Fin   -- paso recursivo
)
SELECT d.Dia, CHOOSE(DATEDIFF(day, '19000101', d.Dia) % 7 + 1, N'lunes', …, N'domingo') AS DiaSemana,
       COUNT(v.PedidoID) AS Pedidos, ISNULL(SUM(v.Total), 0) AS Ventas,
       SUM(ISNULL(SUM(v.Total), 0)) OVER (ORDER BY d.Dia ROWS UNBOUNDED PRECEDING) AS Acumulado
FROM Dias d LEFT JOIN #V v ON v.FechaPedido >= d.Dia AND v.FechaPedido < DATEADD(day, 1, d.Dia)
GROUP BY d.Dia ORDER BY d.Dia
OPTION (MAXRECURSION 31);
```
**Piensas:** "Necesito TODOS los días, también los de venta cero: genero el calendario y hago LEFT JOIN. El 1/1/1900 fue lunes, así el día de la semana no depende del idioma del servidor. Una ventana sobre un agregado (`SUM(SUM(…)) OVER`) me da el acumulado." · **[Ej. 81]**

### Paso 9 · Sucursales: mediana, desviación y z-score
```sql
WITH Stats AS (
    SELECT v.SucursalID, v.Total, e.SucursalID AS SucursalDelEmpleado,
           AVG(v.Total)   OVER (PARTITION BY v.SucursalID) AS Media,
           STDEV(v.Total) OVER (PARTITION BY v.SucursalID) AS Desv,
           PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY v.Total) OVER (PARTITION BY v.SucursalID) AS Mediana
    FROM #V v JOIN Empleados e ON e.EmpleadoID = v.EmpleadoID WHERE v.FechaPedido >= @IniAnio
)
SELECT …, MAX(Media) / NULLIF(MAX(Mediana), 0) AS PromedioSobreMediana,
       SUM(CASE WHEN (Total - Media) / NULLIF(Desv, 0) > 2 THEN 1 ELSE 0 END) AS PedidosAnomalos, …
```
**Piensas:** "z = (valor − media) / desviación. Más de 2 = raro. Si el promedio supera mucho a la mediana, hay pocos pedidos enormes tirando hacia arriba." · **[Ej. 87] [Ej. 88]**

### Paso 10 · Calidad de datos en el mismo resultado
```sql
       SUM(CASE WHEN SucursalDelEmpleado <> SucursalID THEN 1 ELSE 0 END) AS AtendidosPorOtraSucursal,
```
**Piensas:** "Ya tengo el empleado unido: comparo su sucursal con la del pedido. Un % alto es un problema de datos, no de ventas." · **[Ej. 89]**

### Paso 11 · Producto estrella por país, con empates
```sql
RANK() OVER (PARTITION BY ps.NombrePais ORDER BY SUM(d.Cantidad) DESC) AS Puesto
…
WHERE Puesto = 1
```
**Piensas:** "Con ROW_NUMBER perdería productos empatados; RANK les da el puesto 1 a todos." · **[Ej. 91]**

### Paso 12 · RFM en una #temporal y NTILE
```sql
SELECT v.ClienteID, DATEDIFF(day, MAX(v.FechaPedido), @Fin) AS Recencia,
       COUNT(*) AS Frecuencia, SUM(v.Total) AS Monetario, …
INTO #RFM FROM #V v GROUP BY v.ClienteID;
…
NTILE(5) OVER (ORDER BY r.Recencia DESC, r.ClienteID) AS R,
NTILE(5) OVER (ORDER BY r.Frecuencia, r.ClienteID)    AS F,
NTILE(5) OVER (ORDER BY r.Monetario, r.ClienteID)     AS M,
```
**Piensas:** "Tres métricas por cliente, cada una puntuada de 1 a 5. `ClienteID` desempata: sin él, NTILE reparte los empates al azar y el resultado cambia entre ejecuciones." · **[Ej. 83]**

### Paso 13 · Pareto con una ventana acumulada
```sql
SUM(r.Monetario) OVER (ORDER BY r.Monetario DESC, r.ClienteID
                       ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING)
  * 100.0 / SUM(r.Monetario) OVER () AS PctAcumPrevio
… CASE WHEN ISNULL(PctAcumPrevio, 0) < 80 THEN 1 ELSE 0 END AS EnPareto80
```
**Piensas:** "Ordeno de mayor a menor gasto y acumulo **hasta el cliente anterior**: si antes de él no llegábamos al 80 %, él es parte del grupo que lo genera." · **[Ej. 86]**

### Paso 14 · Rachas de meses seguidos (gaps & islands)
```sql
Meses AS (SELECT DISTINCT ClienteID, DATEDIFF(month, '20000101', FechaPedido) AS NumMes FROM #V),
Islas AS (SELECT ClienteID, NumMes,
                 NumMes - ROW_NUMBER() OVER (PARTITION BY ClienteID ORDER BY NumMes) AS Isla FROM Meses),
Rachas AS (SELECT ClienteID, MAX(Largo) AS RachaMaxMeses
           FROM (SELECT ClienteID, Isla, COUNT(*) AS Largo FROM Islas GROUP BY ClienteID, Isla) r
           GROUP BY ClienteID)
```
**Piensas:** "Meses 5,6,7,10 menos su posición 1,2,3,4 dan 4,4,4,6: los consecutivos comparten el mismo número → misma 'isla'. Cuento cada isla y me quedo con la más larga." · **[Ej. 82]**

### Paso 15 · Primer y último producto (marco de ventana)
```sql
FIRST_VALUE(pr.NombreProducto) OVER w AS PrimerProducto,
LAST_VALUE(pr.NombreProducto)  OVER w AS UltimoProducto
…
WINDOW w AS (PARTITION BY v.ClienteID ORDER BY v.FechaPedido, d.DetalleID
             ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING)
```
**Piensas:** "Con ORDER BY, el marco por defecto termina en la fila actual: LAST_VALUE me devolvería la misma fila. Tengo que abrir el marco hasta el final." · **[Ej. 92]**

### Paso 16 · Churn y segmento final
```sql
CASE WHEN p.R >= 4 AND p.F >= 4 AND p.M >= 4 THEN N'Campeón'
     WHEN p.R <= 2 AND p.F >= 4 THEN N'En riesgo' … ELSE N'Regular' END AS Segmento,
CASE WHEN p.PedidosAnioAnterior >= 2 AND p.UltimaCompra < DATEADD(month, -6, @Fin)
     THEN 1 ELSE 0 END AS PerdidoAltoValor
```
**Piensas:** "Junto todas las piezas por cliente en una #C360 y de ahí saco dos resultados: el resumen por segmento y los 10 mejores con su ficha." · **[Ej. 94] [Ej. 83]**

### Paso 17 · Productos que se compran juntos
```sql
Lin AS (SELECT DISTINCT d.PedidoID, d.ProductoID FROM DetallePedidos d JOIN #V v ON … WHERE …año…),
Pares AS (SELECT a.ProductoID AS A, b.ProductoID AS B, COUNT(*) AS Juntos
          FROM Lin a JOIN Lin b ON b.PedidoID = a.PedidoID AND b.ProductoID > a.ProductoID
          GROUP BY a.ProductoID, b.ProductoID)
SELECT TOP (5) …, x.Juntos * 100.0 / (SELECT COUNT(*) FROM Lin WHERE ProductoID = x.A) AS ConfianzaA_B …
```
**Piensas:** "La tabla contra sí misma por el mismo pedido. `>` en vez de `<>` evita (A,A) y no cuenta (B,A) además de (A,B). Confianza = de los pedidos con A, cuántos también tienen B." · **[Ej. 85]**

### Paso 18 · Cohortes con PIVOT dinámico
```sql
SELECT DISTINCT v.ClienteID, CONCAT(YEAR(f.Primera), '-T', DATEPART(quarter, f.Primera)) AS Cohorte,
       DATEDIFF(quarter, f.Primera, v.FechaPedido) AS N
INTO #Coh FROM #V v JOIN (SELECT ClienteID, MIN(FechaPedido) AS Primera FROM #V GROUP BY ClienteID) f ON …;

SELECT @cols = STRING_AGG(QUOTENAME(CONCAT('T', N)), N', ') WITHIN GROUP (ORDER BY N)
FROM (SELECT DISTINCT N FROM #Coh) t;
SET @sql = N'SELECT Cohorte, ' + @cols + N' FROM (…) s PIVOT (COUNT(ClienteID) FOR T IN (' + @cols + N')) p …';
EXEC sys.sp_executesql @sql;
```
**Piensas:** "No sé cuántos trimestres habrá: las columnas tienen que salir de los datos. Armo la lista `[T0], [T1], …` con STRING_AGG y QUOTENAME (que protege los nombres) y ejecuto el PIVOT como SQL dinámico. El SQL dinámico ve las #temporales del procedimiento." · **[Ej. 84] [Ej. 90]**

### Paso 19 · El JSON de salida
```sql
SET @Json = (
    SELECT CONCAT(@Anio, '-', FORMAT(@Mes, '00')) AS Periodo,
           @Pedidos AS [Kpis.Pedidos], @Ventas AS [Kpis.Ventas], …,
           (SELECT Sucursal, VentasMes, VariacionPct FROM @TopSuc FOR JSON PATH) AS TopSucursales,
           (SELECT Segmento, COUNT(*) AS Clientes … FROM #C360 GROUP BY Segmento FOR JSON PATH) AS Segmentos
    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
```
**Piensas:** "El punto en el alias (`Kpis.Ventas`) anida objetos; una subconsulta `FOR JSON` anida arreglos. Después, fuera del proc, lo leo de vuelta con `JSON_VALUE` y `OPENJSON … WITH (…)`." · **[Ej. 98]**

### Paso 20 · Lo que va fuera del reporte
```sql
-- Paginación: OFFSET descarta filas; keyset salta directo
… ORDER BY FechaPedido DESC, PedidoID DESC OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY;
… WHERE FechaPedido < @UltFecha OR (FechaPedido = @UltFecha AND PedidoID < @UltID) …;     -- [96]

-- Concurrencia: comprobar y descontar en UNA sentencia
UPDATE Productos SET Stock = Stock - @Cantidad WHERE ProductoID = @ProductoID AND Stock >= @Cantidad;
IF @@ROWCOUNT = 0 THROW 50002, N'Stock insuficiente …', 1;                                  -- [95]

-- Restricción para el futuro sin validar el pasado
ALTER TABLE Pedidos WITH NOCHECK ADD CONSTRAINT … FOREIGN KEY (EmpleadoID, SucursalID)
    REFERENCES Empleados (EmpleadoID, SucursalID);                                          -- [89]

-- Historial automático de precios
CREATE TABLE lab.ListaPrecios (…, PERIOD FOR SYSTEM_TIME (ValidoDesde, ValidoHasta))
    WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = lab.ListaPreciosHistorial));
SELECT … FROM lab.ListaPrecios FOR SYSTEM_TIME ALL WHERE ProductoID = 1;                    -- [99]
```
**Piensas:** "Un reporte solo lee. Reservar stock, cambiar restricciones o versionar precios son decisiones de diseño del sistema: las pruebo aparte, dentro de `BEGIN TRAN … ROLLBACK` o creando y borrando sus tablas." · **[Ej. 95] [Ej. 96] [Ej. 89] [Ej. 99]**

✅ **Resultado:** `EXEC lab.usp_ReporteEjecutivo 2024, 12` devuelve los 9 resultados y el JSON. Compara con [`integrador_81-100.sql`](integrador_81-100.sql).

---

## Lo que tu cabeza debería quedarse

1. **Contrato primero:** qué entra, qué sale, qué no puede pasar (el futuro, un mes inválido).
2. **Una base, muchos resultados:** filtra una vez en una #temporal indexada.
3. Las técnicas avanzadas son **combinaciones** de lo anterior: agregación condicional (Medio) + ventanas (Avanzado) + procedimientos (Experto).
4. Patrones con nombre que debes reconocer al verlos: *top-N por grupo con empates*, *gaps & islands*, *running total sobre total (Pareto)*, *self-join de pares*, *cohortes*, *z-score*.
5. Determinismo: siempre un desempate en los `ORDER BY` de ventanas que reparten (NTILE, ROW_NUMBER).
6. Cuando las columnas dependen de los datos → SQL dinámico + `QUOTENAME`.

**En PostgreSQL:** un procedimiento no devuelve varios SELECT, así que el reporte es una función que devuelve **cursores con nombre** (`FETCH ALL FROM rs1_kpis`); `WITH RECURSIVE`; `PERCENTILE_CONT` solo como agregado; `STDDEV`; PIVOT dinámico con `COUNT(*) FILTER (…)` y `format('%I')`; JSON con `jsonb_build_object` / `jsonb_to_recordset`; `NOT VALID` en lugar de `WITH NOCHECK`; y el historial de precios se arma con una tabla y un trigger.
