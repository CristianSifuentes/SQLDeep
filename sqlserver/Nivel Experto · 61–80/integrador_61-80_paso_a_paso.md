# Integrador Experto (Ej. 61–80) · Cómo se construyó, paso a paso

> Script final: [`integrador_61-80.sql`](integrador_61-80.sql) · Versión PostgreSQL: `postgresql/Nivel Experto · 61–80/integrador_61-80.sql`

Hasta aquí escribías **consultas**. En este nivel construyes **objetos** que viven en la base (vista, funciones, procedimientos, triggers, índices) y **programas** con variables, IF, WHILE y transacciones. El orden mental cambia: primero las piezas que no dependen de nada, después las que las usan, y siempre con una salida segura (ROLLBACK) para probar.

## El mapa mental

```
             ┌──────────────── ESQUEMA lab (caja de arena) ───────────────┐
             │                                                            │
 LECTURA     │  vw_VentasDetalle [61] ──► fn_TotalCliente [62] ──► usp_ResumenCliente (OUTPUT) [65]
 (objetos)   │         │                  fn_PedidosCliente (TVF) [63]   usp_BuscarPedidos (SQL dinámico) [64][79]
             │                                                            │
 ESCRITURA   │  usp_RegistrarPedido [64][65][68][70][72][77]              │
 (objetos)   │      └─ INSERT DetallePedidos ──► trg DescontarStock [73]  │
             │  UPDATE Productos ──► trg AuditoriaPrecios ──► AuditoriaPrecios [74]
             └────────────────────────────────────────────────────────────┘
 RENDIMIENTO    índice compuesto + INCLUDE, índice filtrado [80]

 PROGRAMAR      DECLARE/SET/IF [68] · WHILE [69] · #temporal [66] · @tabla [67]
 MODIFICAR      UPDATE+OUTPUT [75] · MERGE [76] · UPDATE…FROM [77] · DELETE con JOIN [78]
 PROTEGER       BEGIN TRAN…ROLLBACK [70] · TRY…CATCH [71] · THROW / XACT_ABORT [72]
```

**Orden del script:** Parte 1 crea objetos → Parte 2 los usa leyendo → Parte 3 escribe dentro de una transacción que se deshace → Parte 4 prueba los errores → Parte 5 limpia.

---

## Preparar el terreno

### Paso 1 · Un esquema propio
```sql
IF SCHEMA_ID(N'lab') IS NULL
    EXEC (N'CREATE SCHEMA lab');
GO
```
**Piensas:** "Voy a crear muchos objetos. Si los meto en `dbo` se mezclan con los de los ejercicios. Un esquema `lab` me deja borrarlos todos al final. `CREATE SCHEMA` tiene que ir solo en su lote; por eso lo envuelvo en `EXEC`."

### Paso 2 · Pensar el orden de dependencias
**Piensas:** "La función de total usa `Pedidos`. El procedimiento de resumen usa la función. El de registrar pedidos dispara el trigger. Entonces: vista → funciones → procedimientos que las usan → triggers → procedimientos que escriben." Escribe esa lista antes de escribir código.

---

## Objetos de lectura

### Paso 3 · La vista: guardar un JOIN que usarás muchas veces
```sql
CREATE OR ALTER VIEW lab.vw_VentasDetalle AS
SELECT p.PedidoID, p.FechaPedido, p.Estado, p.ClienteID,
       CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente, …,
       d.Cantidad * d.PrecioUnitario AS Subtotal
FROM DetallePedidos d JOIN Pedidos p ON … JOIN Clientes c ON … ;
GO
```
**Piensas:** "Es el JOIN de 7 tablas del nivel Medio con nombre propio. Desde ahora `FROM lab.vw_VentasDetalle` y listo. Una vista no lleva ORDER BY." · **[Ej. 61]**

### Paso 4 · Función escalar
```sql
CREATE OR ALTER FUNCTION lab.fn_TotalCliente (@ClienteID INT)
RETURNS DECIMAL(12,2)
AS
BEGIN
    RETURN (SELECT ISNULL(SUM(p.Total), 0) FROM Pedidos p
            WHERE p.ClienteID = @ClienteID AND p.Estado <> 'Cancelado');
END;
GO
```
**Piensas:** "Recibe un valor, devuelve UN valor. `ISNULL(…, 0)`: un cliente sin pedidos debe dar 0, no NULL." · **[Ej. 62]**

### Paso 5 · Función de tabla (inline)
```sql
CREATE OR ALTER FUNCTION lab.fn_PedidosCliente (@ClienteID INT, @Desde DATE, @Hasta DATE)
RETURNS TABLE
AS RETURN
    SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total, p.SucursalID
    FROM Pedidos p
    WHERE p.ClienteID = @ClienteID
      AND p.FechaPedido >= @Desde
      AND p.FechaPedido <  DATEADD(day, 1, @Hasta);
GO
```
**Piensas:** "Es una vista con parámetros. 'Hasta inclusive' con fechas que tienen hora = `< día siguiente`." · **[Ej. 63]**

### Paso 6 · Procedimiento con parámetros OUTPUT
```sql
CREATE OR ALTER PROCEDURE lab.usp_ResumenCliente
    @ClienteID INT, @NumPedidos INT OUTPUT, @TotalGastado DECIMAL(12,2) OUTPUT, @UltimoPedido DATETIME2(0) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT @NumPedidos = COUNT(*), @UltimoPedido = MAX(p.FechaPedido) FROM Pedidos p WHERE …;
    SET @TotalGastado = lab.fn_TotalCliente(@ClienteID);       -- reutiliza el Paso 4
END;
GO
```
**Piensas:** "Un procedimiento puede devolver valores sueltos por parámetros OUTPUT, no solo filas. `SELECT @var = …` asigna en vez de mostrar." · **[Ej. 65] [Ej. 62]**

---

## Objetos que reaccionan (triggers)

### Paso 7 · Tabla de auditoría + trigger AFTER UPDATE
```sql
CREATE TABLE lab.AuditoriaPrecios (…, PrecioAnterior, PrecioNuevo, Usuario DEFAULT SUSER_SNAME(), Fecha DEFAULT SYSDATETIME());
GO
CREATE OR ALTER TRIGGER dbo.trg_Integrador_AuditoriaPrecios ON dbo.Productos AFTER UPDATE AS
BEGIN
    INSERT INTO lab.AuditoriaPrecios (ProductoID, PrecioAnterior, PrecioNuevo)
    SELECT d.ProductoID, d.Precio, i.Precio
    FROM inserted i JOIN deleted d ON d.ProductoID = i.ProductoID
    WHERE i.Precio <> d.Precio;
END;
GO
```
**Piensas:** "`deleted` = la fila antes, `inserted` = después. Comparo para registrar solo cambios de precio (el stock también actualiza Productos). Es un JOIN, no una variable: funciona con 1 o con 100 filas." · **[Ej. 74]**

### Paso 8 · Trigger AFTER INSERT que descuenta stock
```sql
CREATE OR ALTER TRIGGER dbo.trg_Integrador_DescontarStock ON dbo.DetallePedidos AFTER INSERT AS
BEGIN
    UPDATE pr SET pr.Stock = pr.Stock - x.Unidades
    FROM Productos pr
    JOIN (SELECT ProductoID, SUM(Cantidad) AS Unidades FROM inserted GROUP BY ProductoID) x
      ON x.ProductoID = pr.ProductoID;
END;
GO
```
**Piensas:** "El error clásico es `DECLARE @id = (SELECT ProductoID FROM inserted)`: solo funciona con una fila. Agrupo `inserted` y hago un UPDATE con JOIN. Si el stock quedara negativo, el `CHECK (Stock >= 0)` de la tabla frena todo." · **[Ej. 73]**

---

## El procedimiento central

### Paso 9 · Firma: parámetro opcional y OUTPUT
```sql
CREATE OR ALTER PROCEDURE lab.usp_RegistrarPedido
    @ClienteID INT, @SucursalID INT, @ProductoID INT, @Cantidad INT,
    @EmpleadoID INT = NULL,          -- opcional
    @PedidoID   INT = NULL OUTPUT    -- devuelve el ID creado
AS
```
· **[Ej. 64] [Ej. 65]**

### Paso 10 · Variables e IF
```sql
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Stock INT, @Precio DECIMAL(10,2), @Msg NVARCHAR(200);
    IF @EmpleadoID IS NULL
        SELECT TOP (1) @EmpleadoID = e.EmpleadoID FROM Empleados e
        WHERE e.SucursalID = @SucursalID AND e.Activo = 1 ORDER BY e.FechaIngreso;
```
**Piensas:** "Si no me pasan empleado, elijo uno de esa sucursal. `XACT_ABORT ON`: ante cualquier error, la transacción se deshace entera." · **[Ej. 68] [Ej. 72]**

### Paso 11 · Transacción + validación con bloqueo + THROW
```sql
    BEGIN TRY
        BEGIN TRAN;
        SELECT @Stock = pr.Stock, @Precio = pr.Precio
        FROM Productos pr WITH (UPDLOCK, HOLDLOCK)
        WHERE pr.ProductoID = @ProductoID;

        IF @Stock IS NULL
            THROW 50000, N'El producto no existe.', 1;
        ELSE IF @Stock < @Cantidad
        BEGIN
            SET @Msg = CONCAT(N'Stock insuficiente … hay ', @Stock, N', se piden ', @Cantidad);
            THROW 50001, @Msg, 1;
        END;
```
**Piensas:** "Leo el stock **bloqueando la fila** hasta el COMMIT: así nadie vende esa unidad entre mi lectura y mi INSERT. Si no alcanza, lanzo mi propio error." · **[Ej. 70] [Ej. 72] [Ej. 68]**

### Paso 12 · INSERT, SCOPE_IDENTITY y el trigger en acción
```sql
        INSERT INTO Pedidos (…) VALUES (@ClienteID, @SucursalID, @EmpleadoID, SYSDATETIME(), N'En proceso', 0);
        SET @PedidoID = SCOPE_IDENTITY();
        INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
        VALUES (@PedidoID, @ProductoID, @Cantidad, @Precio);      -- dispara el trigger del Paso 8
```
**Piensas:** "`SCOPE_IDENTITY()` = el ID que generó MI insert (no el de un trigger, como pasaría con `@@IDENTITY`)." · **[Ej. 70] [Ej. 73]**

### Paso 13 · Recalcular el total con UPDATE … FROM, COMMIT y CATCH
```sql
        UPDATE p SET p.Total = x.Suma
        FROM Pedidos p
        JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS Suma
              FROM DetallePedidos WHERE PedidoID = @PedidoID GROUP BY PedidoID) x ON x.PedidoID = p.PedidoID;
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;                       -- re-lanza el error original a quien llamó
    END CATCH
END;
GO
```
**Piensas:** "Patrón de transacción robusta: TRY → BEGIN TRAN → trabajo → COMMIT; CATCH → si quedó algo abierto, ROLLBACK → THROW para que quien llama se entere." · **[Ej. 77] [Ej. 71] [Ej. 72]**

### Paso 14 · Buscador con SQL dinámico seguro
```sql
CREATE OR ALTER PROCEDURE lab.usp_BuscarPedidos @Estado NVARCHAR(20) = NULL, @SucursalID INT = NULL, @Desde DATE = NULL AS
BEGIN
    DECLARE @sql NVARCHAR(MAX) = N'SELECT … FROM dbo.Pedidos p WHERE 1 = 1';
    IF @Estado     IS NOT NULL SET @sql += N' AND p.Estado = @pEstado';
    IF @SucursalID IS NOT NULL SET @sql += N' AND p.SucursalID = @pSucursalID';
    IF @Desde      IS NOT NULL SET @sql += N' AND p.FechaPedido >= @pDesde';
    EXEC sys.sp_executesql @sql, N'@pEstado NVARCHAR(20), @pSucursalID INT, @pDesde DATE',
         @pEstado = @Estado, @pSucursalID = @SucursalID, @pDesde = @Desde;
END;
GO
```
**Piensas:** "Concateno el **texto del filtro**, nunca el **valor**. Los valores viajan como parámetros → imposible inyectar SQL. `WHERE 1 = 1` me deja agregar todos los filtros con `AND`." · **[Ej. 79] [Ej. 64]**

### Paso 15 · Índices para la consulta más frecuente
```sql
CREATE NONCLUSTERED INDEX IX_Integrador_Pedidos_Cliente_Fecha
    ON dbo.Pedidos (ClienteID, FechaPedido) INCLUDE (Estado, Total, SucursalID);
CREATE NONCLUSTERED INDEX IX_Integrador_Pedidos_EnProceso
    ON dbo.Pedidos (FechaPedido) INCLUDE (ClienteID, Total) WHERE Estado = N'En proceso';
```
**Piensas:** "Llave: primero la columna de igualdad (`ClienteID = …`), después la de rango (`FechaPedido >= …`). `INCLUDE` agrega lo que el SELECT muestra para que no vuelva a la tabla. El filtrado solo guarda las filas 'En proceso'." · **[Ej. 80]**

---

## Usarlo todo

### Paso 16 · Programar en lotes: #temporal, @tabla, IF, WHILE
```sql
SELECT … INTO #Gasto2024 FROM lab.vw_VentasDetalle v WHERE … GROUP BY …;   -- [66]
CREATE CLUSTERED INDEX IX_Gasto ON #Gasto2024 (Gasto2024 DESC);

DECLARE @Top10 TABLE (ProductoID INT PRIMARY KEY, Unidades INT);           -- [67]
INSERT INTO @Top10 SELECT TOP (10) …;

IF @Nombre IS NULL PRINT 'No existe'; ELSE IF @Stock < 20 PRINT … ; ELSE PRINT …;   -- [68]

WHILE @m < '2025-01-01' BEGIN INSERT INTO @Meses VALUES (@m); SET @m = DATEADD(month, 1, @m); END;  -- [69]
```
**Piensas:** "#temporal: dura la sesión, admite índices. @tabla: dura el lote, ideal para pocas filas. El WHILE arma un calendario y un LEFT JOIN muestra los meses en cero." · **[Ej. 66] [Ej. 67] [Ej. 68] [Ej. 69]**

### Paso 17 · Usar las funciones y procedimientos
```sql
SELECT * FROM lab.fn_PedidosCliente(81, '2024-01-01', '2024-12-31');
SELECT … FROM Clientes c CROSS APPLY lab.fn_PedidosCliente(c.ClienteID, '2024-12-01', '2024-12-31') f …;
EXEC lab.usp_ResumenCliente 33, @n OUTPUT, @total OUTPUT, @ultimo OUTPUT;
EXEC lab.usp_BuscarPedidos @Estado = N'Enviado', @Desde = '2024-10-01';
SET STATISTICS IO ON; SELECT … WHERE ClienteID = 81 AND …; SET STATISTICS IO OFF;
```
**Piensas:** "`CROSS APPLY` llama a la función una vez por cliente pasándole la columna de afuera. `OUTPUT` también se escribe al llamar." · **[Ej. 63] [Ej. 65] [Ej. 79] [Ej. 80]**

### Paso 18 · Escribir dentro de una transacción que se deshace
```sql
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRAN;
    EXEC lab.usp_RegistrarPedido @ClienteID = 7, @SucursalID = 8, @ProductoID = 21, @Cantidad = 2,
                                 @PedidoID = @NuevoPedido OUTPUT;
    UPDATE pr SET pr.Precio = ROUND(pr.Precio * 1.05, 2)
    OUTPUT inserted.ProductoID, inserted.NombreProducto, deleted.Precio, inserted.Precio INTO @Cambios
    FROM Productos pr JOIN Categorias ca ON … WHERE ca.NombreCategoria = N'Materiales de Arte';
    MERGE Productos AS t USING #Staging AS s ON t.CodigoProducto = s.CodigoProducto
    WHEN MATCHED THEN UPDATE …  WHEN NOT MATCHED BY TARGET THEN INSERT …
    OUTPUT $action, … INTO @Merge;
```
**Piensas:** "Todo lo que modifica va entre `BEGIN TRAN` y `ROLLBACK`: practico sin romper la base. `OUTPUT` me muestra antes/después en la misma sentencia; como Productos tiene triggers, necesita `INTO` una tabla. `MERGE` decide fila por fila si actualiza o inserta, y `$action` me dice qué hizo." · **[Ej. 70] [Ej. 75] [Ej. 74] [Ej. 76]**

### Paso 19 · Validar, corregir y borrar respetando las FK
```sql
    UPDATE Pedidos SET Total = Total + 100 WHERE PedidoID = 5;           -- error simulado
    SELECT … WHERE p.Total <> x.SumaDetalle;                              -- detectar
    UPDATE p SET p.Total = x.SumaDetalle FROM Pedidos p JOIN (…) x … WHERE p.Total <> x.SumaDetalle;
    PRINT CONCAT('Corregidos: ', @@ROWCOUNT);                            -- leerlo JUSTO después
    DELETE d FROM DetallePedidos d JOIN Pedidos p ON … WHERE p.Estado = N'Cancelado';   -- hijos primero
    DELETE FROM Pedidos WHERE Estado = N'Cancelado';                                     -- padres después
    ROLLBACK;
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; THROW; END CATCH;
```
**Piensas:** "`@@ROWCOUNT` se pisa con la siguiente sentencia: guárdalo o úsalo de inmediato. Para borrar, primero los hijos (que tienen la FK) y después los padres." · **[Ej. 77] [Ej. 78]**

### Paso 20 · Probar los errores y limpiar
```sql
BEGIN TRY
    EXEC lab.usp_RegistrarPedido 7, 8, 14, 999, NULL, @Pedido OUTPUT;   -- no alcanza
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER(), ERROR_LINE(), ERROR_PROCEDURE(), ERROR_MESSAGE(), @@TRANCOUNT;
END CATCH;

DROP TRIGGER IF EXISTS dbo.trg_Integrador_DescontarStock; …
DROP PROCEDURE IF EXISTS …; DROP FUNCTION IF EXISTS …; DROP VIEW IF EXISTS …; DROP SCHEMA IF EXISTS lab;
```
**Piensas:** "Un sistema no está terminado hasta que pruebo el camino feliz **y** el de error. Al final borro en orden inverso de dependencia, y los triggers primero porque afectan a los demás ejercicios." · **[Ej. 71] [Ej. 72]**

✅ **Resultado:** el script corre completo sin errores y deja la base igual que antes. Compara con [`integrador_61-80.sql`](integrador_61-80.sql).

---

## Lo que tu cabeza debería quedarse

1. **Dependencias primero:** crea de abajo hacia arriba, borra de arriba hacia abajo.
2. **Vista** = consulta con nombre · **función** = devuelve valor o tabla · **procedimiento** = programa (puede escribir) · **trigger** = programa que reacciona.
3. Triggers y procedimientos piensan en **conjuntos** (JOIN con `inserted`), nunca en "una fila".
4. Patrón de escritura segura: `XACT_ABORT ON` + `TRY` + `BEGIN TRAN` + `COMMIT` / `CATCH` + `ROLLBACK` + `THROW`.
5. SQL dinámico: concatena estructura, pasa valores como parámetros.
6. Índice: igualdad → rango → `INCLUDE` lo que se muestra.

**En PostgreSQL** el mismo diseño cambia de forma: variables/IF/WHILE solo dentro de `DO $$ … $$` o funciones; un trigger es una función `RETURNS trigger` + `CREATE TRIGGER … REFERENCING NEW TABLE AS inserted`; `SCOPE_IDENTITY()` → `RETURNING … INTO`; `OUTPUT` → `RETURNING`; `THROW` → `RAISE EXCEPTION`; `sp_executesql` → `EXECUTE … USING`; no hace falta `XACT_ABORT` (todo error ya aborta la transacción).
