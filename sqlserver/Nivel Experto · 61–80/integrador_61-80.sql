/* ========================================================================
   Integrador · Nivel Experto · Ejercicios 61–80
   ========================================================================

   Escenario de negocio:
     "Montemos un mini módulo de ventas: una vista de ventas, funciones
      para consultar clientes, un procedimiento que registre pedidos de
      forma segura (valida stock, usa transacción y devuelve el ID), un
      buscador con filtros opcionales, auditoría de precios y los índices
      que necesita la consulta más frecuente. Después lo usamos todo y
      dejamos la base como estaba."

   A diferencia de los niveles anteriores, aquí no alcanza con un SELECT:
   el nivel trata de OBJETOS (vistas, funciones, procedimientos, triggers,
   índices) y de PROGRAMACIÓN (variables, IF, WHILE, transacciones). Por eso
   es un script por partes, que se ejecuta completo de arriba abajo (F5):

     Parte 1 · Crear los objetos (esquema lab, para no mezclarlos con dbo)
     Parte 2 · Usarlos en modo lectura (no cambia datos)
     Parte 3 · Usarlos escribiendo datos, dentro de BEGIN TRAN … ROLLBACK
     Parte 4 · Probar el camino de error (TRY…CATCH + THROW)
     Parte 5 · Limpieza: borra todo lo creado (coméntala si quieres
               conservar los objetos para jugar con ellos)

   ⚠ Si tienes creado el trigger de tu Ej. 73, bórralo antes: con los dos
     activos el stock se descontaría dos veces.

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N:
    61  CREATE VIEW                   71  TRY…CATCH · ERROR_*()
    62  Función escalar               72  THROW · XACT_ABORT
    63  Función de tabla + CROSS APPLY 73 Trigger AFTER INSERT (inserted)
    64  Parámetro opcional (= NULL)   74  Trigger de auditoría (inserted/deleted)
    65  Parámetros OUTPUT             75  UPDATE con JOIN + OUTPUT
    66  #tabla temporal · SELECT INTO  76  MERGE · $action
    67  Variable de tabla             77  UPDATE … FROM · @@ROWCOUNT
    68  DECLARE · SET · IF…ELSE       78  DELETE con JOIN · orden por FK
    69  WHILE                         79  sp_executesql (SQL dinámico seguro)
    70  BEGIN TRAN · SCOPE_IDENTITY   80  Índice compuesto · INCLUDE · filtrado
   ======================================================================== */
USE Musa;
GO
SET NOCOUNT ON;              -- menos ruido de "(N rows affected)"
SET QUOTED_IDENTIFIER ON;    -- obligatorio para el índice filtrado (sqlcmd lo trae apagado; SSMS/ADS encendido)
SET ANSI_NULLS ON;
GO

/* ************************************************************************
   PARTE 1 · CREAR LOS OBJETOS
   ************************************************************************ */

IF SCHEMA_ID(N'lab') IS NULL
    EXEC (N'CREATE SCHEMA lab');                                         -- CREATE SCHEMA debe ir solo en su lote
GO

-- 1.1 Vista: una fila por línea vendida ---------------------------------- [Ej. 61]
CREATE OR ALTER VIEW lab.vw_VentasDetalle
AS
SELECT p.PedidoID, p.FechaPedido, p.Estado, p.ClienteID,
       CONCAT(c.Nombre, ' ', c.Apellido)   AS Cliente,
       s.SucursalID, s.NombreSucursal      AS Sucursal,
       ps.NombrePais                       AS PaisSucursal,
       pr.ProductoID, pr.NombreProducto    AS Producto,
       ca.NombreCategoria                  AS Categoria,
       d.Cantidad, d.PrecioUnitario,
       d.Cantidad * d.PrecioUnitario       AS Subtotal
FROM DetallePedidos d
JOIN Pedidos p     ON p.PedidoID     = d.PedidoID
JOIN Clientes c    ON c.ClienteID    = p.ClienteID
JOIN Sucursales s  ON s.SucursalID   = p.SucursalID
JOIN Paises ps     ON ps.PaisID      = s.PaisID
JOIN Productos pr  ON pr.ProductoID  = d.ProductoID
JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID;                   -- una vista no lleva ORDER BY
GO

-- 1.2 Función escalar: total gastado por un cliente --------------------- [Ej. 62]
CREATE OR ALTER FUNCTION lab.fn_TotalCliente (@ClienteID INT)
RETURNS DECIMAL(12,2)
AS
BEGIN
    RETURN (SELECT ISNULL(SUM(p.Total), 0)                               -- 0 (no NULL) si no tiene pedidos
            FROM Pedidos p
            WHERE p.ClienteID = @ClienteID
              AND p.Estado <> 'Cancelado');
END;
GO

-- 1.3 Función de tabla (inline): pedidos de un cliente entre fechas ----- [Ej. 63]
CREATE OR ALTER FUNCTION lab.fn_PedidosCliente (@ClienteID INT, @Desde DATE, @Hasta DATE)
RETURNS TABLE
AS
RETURN
    SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total, p.SucursalID
    FROM Pedidos p
    WHERE p.ClienteID   = @ClienteID
      AND p.FechaPedido >= @Desde
      AND p.FechaPedido <  DATEADD(day, 1, @Hasta);                      -- "ambas incluidas" con fechas que tienen hora
GO

-- 1.4 Procedimiento con parámetros OUTPUT ------------------------------- [Ej. 65]
CREATE OR ALTER PROCEDURE lab.usp_ResumenCliente
    @ClienteID    INT,
    @NumPedidos   INT           OUTPUT,
    @TotalGastado DECIMAL(12,2) OUTPUT,
    @UltimoPedido DATETIME2(0)  OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT @NumPedidos   = COUNT(*),
           @UltimoPedido = MAX(p.FechaPedido)
    FROM Pedidos p
    WHERE p.ClienteID = @ClienteID
      AND p.Estado <> 'Cancelado';

    SET @TotalGastado = lab.fn_TotalCliente(@ClienteID);                 -- [Ej. 62] reutiliza la función escalar
END;
GO

-- 1.5 Tabla de auditoría + trigger AFTER UPDATE en Productos ------------ [Ej. 74]
IF OBJECT_ID(N'lab.AuditoriaPrecios') IS NULL
    CREATE TABLE lab.AuditoriaPrecios (
        AuditoriaID    INT IDENTITY(1,1) PRIMARY KEY,
        ProductoID     INT           NOT NULL,
        PrecioAnterior DECIMAL(10,2) NOT NULL,
        PrecioNuevo    DECIMAL(10,2) NOT NULL,
        Usuario        SYSNAME       NOT NULL DEFAULT SUSER_SNAME(),
        Fecha          DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME()
    );
GO
CREATE OR ALTER TRIGGER dbo.trg_Integrador_AuditoriaPrecios              -- el trigger vive en el esquema de su tabla
ON dbo.Productos
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO lab.AuditoriaPrecios (ProductoID, PrecioAnterior, PrecioNuevo)
    SELECT d.ProductoID, d.Precio, i.Precio
    FROM inserted i                                                      -- inserted = cómo quedó la fila
    JOIN deleted  d ON d.ProductoID = i.ProductoID                       -- deleted  = cómo estaba antes
    WHERE i.Precio <> d.Precio;                                          -- solo si cambió el PRECIO (no el stock)
END;
GO

-- 1.6 Trigger AFTER INSERT en DetallePedidos: descuenta stock ----------- [Ej. 73]
CREATE OR ALTER TRIGGER dbo.trg_Integrador_DescontarStock
ON dbo.DetallePedidos
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE pr
       SET pr.Stock = pr.Stock - x.Unidades
    FROM Productos pr
    JOIN (SELECT ProductoID, SUM(Cantidad) AS Unidades                   -- agrupa: funciona aunque se inserten
          FROM inserted                                                  -- VARIAS filas en una sola sentencia
          GROUP BY ProductoID) AS x
      ON x.ProductoID = pr.ProductoID;
    -- Si el stock quedara negativo, el CHECK (Stock >= 0) de Productos
    -- hace fallar la sentencia y todo se deshace.
END;
GO

-- 1.7 Procedimiento transaccional: registrar un pedido ------------------ [Ej. 64/65/68/70/72/77]
CREATE OR ALTER PROCEDURE lab.usp_RegistrarPedido
    @ClienteID  INT,
    @SucursalID INT,
    @ProductoID INT,
    @Cantidad   INT,
    @EmpleadoID INT = NULL,                                              -- [Ej. 64] opcional: si no viene, se elige uno
    @PedidoID   INT = NULL OUTPUT                                        -- [Ej. 65] devuelve el ID creado
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;                                                   -- [Ej. 72] cualquier error deshace la transacción

    DECLARE @Stock INT, @Precio DECIMAL(10,2), @Msg NVARCHAR(200);       -- [Ej. 68] DECLARE

    IF @EmpleadoID IS NULL                                               -- [Ej. 68] IF
        SELECT TOP (1) @EmpleadoID = e.EmpleadoID                        --          SELECT que asigna a una variable
        FROM Empleados e
        WHERE e.SucursalID = @SucursalID AND e.Activo = 1
        ORDER BY e.FechaIngreso;

    BEGIN TRY
        BEGIN TRAN;                                                      -- [Ej. 70] todo o nada

        SELECT @Stock  = pr.Stock,
               @Precio = pr.Precio
        FROM Productos pr WITH (UPDLOCK, HOLDLOCK)                       -- bloquea la fila hasta el COMMIT
        WHERE pr.ProductoID = @ProductoID;                               -- (nadie más vende esa unidad mientras tanto)

        IF @Stock IS NULL
            THROW 50000, N'El producto no existe.', 1;                   -- [Ej. 72] THROW (el ; previo es obligatorio)
        ELSE IF @Stock < @Cantidad                                       -- [Ej. 68] ELSE IF
        BEGIN
            SET @Msg = CONCAT(N'Stock insuficiente para el producto ', @ProductoID,
                              N': hay ', @Stock, N', se piden ', @Cantidad, N'.');
            THROW 50001, @Msg, 1;                                        -- [Ej. 72] error 50001 del enunciado
        END;

        INSERT INTO Pedidos (ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total)
        VALUES (@ClienteID, @SucursalID, @EmpleadoID, SYSDATETIME(), N'En proceso', 0);
        SET @PedidoID = SCOPE_IDENTITY();                                -- [Ej. 70] el ID que generó ESTE INSERT

        INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
        VALUES (@PedidoID, @ProductoID, @Cantidad, @Precio);             -- [Ej. 73] aquí dispara el trigger de stock

        UPDATE p                                                         -- [Ej. 77] UPDATE … FROM: total = suma del detalle
           SET p.Total = x.Suma
        FROM Pedidos p
        JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS Suma
              FROM DetallePedidos
              WHERE PedidoID = @PedidoID
              GROUP BY PedidoID) AS x
          ON x.PedidoID = p.PedidoID;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;                                     -- [Ej. 71] deshacer antes de re-lanzar
        THROW;                                                           -- [Ej. 72] re-lanza el error original
    END CATCH
END;
GO

-- 1.8 Buscador con filtros opcionales y SQL dinámico seguro ------------- [Ej. 64/79]
CREATE OR ALTER PROCEDURE lab.usp_BuscarPedidos
    @Estado     NVARCHAR(20) = NULL,
    @SucursalID INT          = NULL,
    @Desde      DATE         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'
SELECT p.PedidoID, p.FechaPedido, p.Estado, p.SucursalID, p.Total
FROM dbo.Pedidos p
WHERE 1 = 1';
    -- Solo se agregan los filtros que vienen con valor. Los VALORES nunca
    -- se concatenan: viajan como parámetros (@pEstado, …) -> sin SQL injection.
    IF @Estado     IS NOT NULL SET @sql += N' AND p.Estado = @pEstado';
    IF @SucursalID IS NOT NULL SET @sql += N' AND p.SucursalID = @pSucursalID';
    IF @Desde      IS NOT NULL SET @sql += N' AND p.FechaPedido >= @pDesde';
    SET @sql += N' ORDER BY p.FechaPedido DESC;';

    PRINT @sql;                                                          -- para ver qué SQL se armó
    EXEC sys.sp_executesql @sql,
         N'@pEstado NVARCHAR(20), @pSucursalID INT, @pDesde DATE',
         @pEstado = @Estado, @pSucursalID = @SucursalID, @pDesde = @Desde;
END;
GO

-- 1.9 Índices para la consulta más frecuente ---------------------------- [Ej. 80]
DROP INDEX IF EXISTS IX_Integrador_Pedidos_Cliente_Fecha ON dbo.Pedidos;
DROP INDEX IF EXISTS IX_Integrador_Pedidos_EnProceso     ON dbo.Pedidos;
CREATE NONCLUSTERED INDEX IX_Integrador_Pedidos_Cliente_Fecha
    ON dbo.Pedidos (ClienteID, FechaPedido)                              -- igualdad primero, rango después
    INCLUDE (Estado, Total, SucursalID);                                 -- cubre el SELECT: no vuelve a la tabla
CREATE NONCLUSTERED INDEX IX_Integrador_Pedidos_EnProceso
    ON dbo.Pedidos (FechaPedido)
    INCLUDE (ClienteID, Total)
    WHERE Estado = N'En proceso';                                        -- índice filtrado: solo esas filas
GO


/* ************************************************************************
   PARTE 2 · USARLOS EN MODO LECTURA
   ************************************************************************ */

-- 2.1 Vista + #tabla temporal + función escalar: segmentar clientes 2024 - [Ej. 61/62/66]
DROP TABLE IF EXISTS #Gasto2024;
SELECT v.ClienteID,
       v.Cliente,
       COUNT(DISTINCT v.PedidoID) AS Pedidos,
       SUM(v.Subtotal)            AS Gasto2024
INTO #Gasto2024                                                          -- [Ej. 66] SELECT INTO crea la tabla
FROM lab.vw_VentasDetalle v                                              -- [Ej. 61] la vista se usa como una tabla
WHERE v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01'
  AND v.Estado <> 'Cancelado'
GROUP BY v.ClienteID, v.Cliente;

CREATE CLUSTERED INDEX IX_Gasto ON #Gasto2024 (Gasto2024 DESC);          -- [Ej. 66] a una #temporal se le pueden crear índices

SELECT TOP (10)
       g.Cliente, g.Pedidos, g.Gasto2024,
       lab.fn_TotalCliente(g.ClienteID)            AS GastoHistorico,    -- [Ej. 62] función escalar fila por fila
       CASE WHEN g.Gasto2024 >= 3000 THEN 'Alto'
            WHEN g.Gasto2024 >= 1000 THEN 'Medio'
            ELSE 'Bajo' END                        AS Segmento
FROM #Gasto2024 g
ORDER BY g.Gasto2024 DESC;
GO

-- 2.2 Variable de tabla: top 10 vendidos y cuáles reponer --------------- [Ej. 67]
DECLARE @Top10 TABLE (ProductoID INT PRIMARY KEY, Unidades INT NOT NULL);

INSERT INTO @Top10 (ProductoID, Unidades)
SELECT TOP (10) d.ProductoID, SUM(d.Cantidad)
FROM DetallePedidos d
GROUP BY d.ProductoID
ORDER BY SUM(d.Cantidad) DESC;

SELECT pr.NombreProducto, t.Unidades AS VendidasHistorico, pr.Stock,
       CASE WHEN pr.Stock < t.Unidades THEN 'Reponer' ELSE 'OK' END AS Accion
FROM @Top10 t
JOIN Productos pr ON pr.ProductoID = t.ProductoID
ORDER BY t.Unidades DESC;
GO

-- 2.3 Variables + IF…ELSE + PRINT --------------------------------------- [Ej. 68]
DECLARE @ProductoID INT = 14, @Nombre NVARCHAR(120), @Stock INT;
SELECT @Nombre = NombreProducto, @Stock = Stock
FROM Productos WHERE ProductoID = @ProductoID;

IF @Nombre IS NULL
    PRINT 'No existe';
ELSE IF @Stock < 20
    PRINT CONCAT('Reponer: ', @Nombre, ' (stock ', @Stock, ')');
ELSE
    PRINT CONCAT('OK: ', @Nombre);
GO

-- 2.4 WHILE: calendario de 2024 + ventas de la Sucursal La Paz ----------- [Ej. 69]
DECLARE @Meses TABLE (Inicio DATE PRIMARY KEY);
DECLARE @m DATE = '2024-01-01';
WHILE @m < '2025-01-01'                                                  -- 12 vueltas, una por mes
BEGIN
    INSERT INTO @Meses (Inicio) VALUES (@m);
    SET @m = DATEADD(month, 1, @m);
END;

SELECT FORMAT(m.Inicio, 'yyyy-MM')     AS Mes,
       COUNT(DISTINCT v.PedidoID)      AS Pedidos,                       -- 0 en los meses sin ventas …
       ISNULL(SUM(v.Subtotal), 0)      AS Ventas                         -- … gracias al LEFT JOIN al calendario
FROM @Meses m
LEFT JOIN lab.vw_VentasDetalle v
       ON v.FechaPedido >= m.Inicio
      AND v.FechaPedido <  DATEADD(month, 1, m.Inicio)
      AND v.SucursalID = 16
      AND v.Estado <> 'Cancelado'
GROUP BY m.Inicio
ORDER BY m.Inicio;
GO

-- 2.5 Función de tabla sola y con CROSS APPLY --------------------------- [Ej. 63]
SELECT * FROM lab.fn_PedidosCliente(81, '2024-01-01', '2024-12-31');

SELECT CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente, f.*
FROM Clientes c
JOIN TiposCliente tc ON tc.TipoClienteID = c.TipoClienteID
CROSS APPLY lab.fn_PedidosCliente(c.ClienteID, '2024-12-01', '2024-12-31') AS f  -- la función recibe la columna de afuera
WHERE tc.NombreTipo = N'Corporativo'
ORDER BY f.FechaPedido;
GO

-- 2.6 Procedimiento con parámetros OUTPUT ------------------------------- [Ej. 65]
DECLARE @n INT, @total DECIMAL(12,2), @ultimo DATETIME2(0);
EXEC lab.usp_ResumenCliente @ClienteID    = 33,
                            @NumPedidos   = @n      OUTPUT,              -- OUTPUT también al llamar
                            @TotalGastado = @total  OUTPUT,
                            @UltimoPedido = @ultimo OUTPUT;
SELECT 33 AS ClienteID, @n AS NumPedidos, @total AS TotalGastado, @ultimo AS UltimoPedido;
GO

-- 2.7 Buscador dinámico + índices --------------------------------------- [Ej. 79/80]
EXEC lab.usp_BuscarPedidos @Estado = N'Enviado', @Desde = '2024-10-01'; -- @SucursalID no viene: no entra al WHERE

SET STATISTICS IO ON;                                                    -- mira la pestaña Messages: "logical reads"
SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total
FROM Pedidos p
WHERE p.ClienteID = 81
  AND p.FechaPedido >= '2024-01-01' AND p.FechaPedido < '2025-01-01';    -- la cubre IX_Integrador_Pedidos_Cliente_Fecha
SET STATISTICS IO OFF;

SELECT i.name AS Indice, i.type_desc AS Tipo, i.has_filter AS Filtrado, i.filter_definition AS Filtro
FROM sys.indexes i
WHERE i.object_id = OBJECT_ID(N'dbo.Pedidos')
ORDER BY i.index_id;
GO


/* ************************************************************************
   PARTE 3 · ESCRIBIR DATOS (todo dentro de una transacción que se deshace)
   ************************************************************************ */
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRAN;                                                          -- [Ej. 70] transacción de práctica

    -- 3.1 Registrar un pedido con el procedimiento -------------------- [Ej. 64/65/70/73]
    DECLARE @StockAntes INT = (SELECT Stock FROM Productos WHERE ProductoID = 21);
    DECLARE @NuevoPedido INT;

    EXEC lab.usp_RegistrarPedido @ClienteID = 7, @SucursalID = 8,
                                 @ProductoID = 21, @Cantidad = 2,        -- sin @EmpleadoID: lo elige el procedimiento
                                 @PedidoID = @NuevoPedido OUTPUT;

    SELECT N'3.1 Pedido nuevo' AS Paso, f.*, @StockAntes AS StockAntes,
           (SELECT Stock FROM Productos WHERE ProductoID = 21) AS StockDespues   -- el trigger lo descontó
    FROM lab.fn_PedidosCliente(7, CAST(SYSDATETIME() AS DATE), CAST(SYSDATETIME() AS DATE)) f
    WHERE f.PedidoID = @NuevoPedido;

    -- 3.2 Subir 5 % Materiales de Arte, ver antes/después y la auditoría [Ej. 74/75]
    DECLARE @Cambios TABLE (ProductoID INT, Producto NVARCHAR(120),
                            PrecioAntes DECIMAL(10,2), PrecioDespues DECIMAL(10,2));
    UPDATE pr
       SET pr.Precio = ROUND(pr.Precio * 1.05, 2)
    OUTPUT inserted.ProductoID, inserted.NombreProducto,                 -- [Ej. 75] OUTPUT: deleted = antes,
           deleted.Precio, inserted.Precio                               --          inserted = después
      INTO @Cambios                                                      --   con triggers en la tabla, OUTPUT necesita INTO
    FROM Productos pr
    JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID                -- [Ej. 75] UPDATE con JOIN
    WHERE ca.NombreCategoria = N'Materiales de Arte';

    SELECT N'3.2 OUTPUT' AS Paso, * FROM @Cambios;
    SELECT N'3.2 Auditoría' AS Paso, * FROM lab.AuditoriaPrecios;        -- [Ej. 74] la llenó el trigger

    -- 3.3 MERGE desde una tabla de staging ----------------------------- [Ej. 76]
    DROP TABLE IF EXISTS #Staging;
    CREATE TABLE #Staging (CodigoProducto VARCHAR(20), NombreProducto NVARCHAR(120),
                           CategoriaID INT, Precio DECIMAL(10,2), Stock INT);
    INSERT INTO #Staging VALUES
        ('PINT-002', NULL,                               1, 359.99,  50),
        ('LIB-005',  N'Guayasamín - Obra Esencial',      6,  19.99, 120),
        ('ILUS-005', N'Lámina Colibríes de Colombia',    8,  29.99,  80);

    DECLARE @Merge TABLE (Accion NVARCHAR(10), CodigoProducto VARCHAR(20), Producto NVARCHAR(120),
                          PrecioAntes DECIMAL(10,2), PrecioDespues DECIMAL(10,2));
    MERGE Productos AS t
    USING #Staging  AS s
       ON t.CodigoProducto = s.CodigoProducto
    WHEN MATCHED THEN                                                    -- ya existe -> actualizar
        UPDATE SET t.Precio = s.Precio, t.Stock = s.Stock
    WHEN NOT MATCHED BY TARGET THEN                                      -- no existe -> insertar
        INSERT (CodigoProducto, NombreProducto, CategoriaID, Precio, Stock)
        VALUES (s.CodigoProducto, s.NombreProducto, s.CategoriaID, s.Precio, s.Stock)
    OUTPUT $action, inserted.CodigoProducto, inserted.NombreProducto,    -- [Ej. 76] $action dice qué pasó en cada fila
           deleted.Precio, inserted.Precio
      INTO @Merge;                                                       -- MERGE siempre termina en ;

    SELECT N'3.3 MERGE' AS Paso, * FROM @Merge;

    -- 3.4 Validar totales: simular un error y corregirlo --------------- [Ej. 77]
    UPDATE Pedidos SET Total = Total + 100 WHERE PedidoID = 5;           -- el "error" simulado

    SELECT N'3.4 Descuadrados' AS Paso, p.PedidoID, p.Total, x.SumaDetalle,
           p.Total - x.SumaDetalle AS Diferencia
    FROM Pedidos p
    JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS SumaDetalle
          FROM DetallePedidos GROUP BY PedidoID) AS x
      ON x.PedidoID = p.PedidoID
    WHERE p.Total <> x.SumaDetalle;

    UPDATE p
       SET p.Total = x.SumaDetalle
    FROM Pedidos p
    JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS SumaDetalle
          FROM DetallePedidos GROUP BY PedidoID) AS x
      ON x.PedidoID = p.PedidoID
    WHERE p.Total <> x.SumaDetalle;
    PRINT CONCAT('3.4 Totales corregidos: ', @@ROWCOUNT);                -- [Ej. 77] @@ROWCOUNT: léelo JUSTO después

    -- 3.5 Borrar los cancelados respetando las FK ---------------------- [Ej. 78]
    DELETE d                                                             -- primero los HIJOS (DetallePedidos) …
    FROM DetallePedidos d
    JOIN Pedidos p ON p.PedidoID = d.PedidoID
    WHERE p.Estado = N'Cancelado';
    PRINT CONCAT('3.5 Líneas de detalle borradas: ', @@ROWCOUNT);

    DELETE FROM Pedidos WHERE Estado = N'Cancelado';                     -- … después los PADRES (Pedidos)
    PRINT CONCAT('3.5 Pedidos borrados: ', @@ROWCOUNT);

    ROLLBACK;                                                            -- práctica: deshace TODO lo de la Parte 3
    PRINT 'Parte 3: ROLLBACK hecho, la base quedó como estaba.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;                                         -- [Ej. 71] si algo falló, también se deshace
    THROW;
END CATCH;
GO
SET XACT_ABORT OFF;
GO

-- Comprobación: nada de la Parte 3 quedó guardado
SELECT (SELECT Stock FROM Productos WHERE ProductoID = 21)                    AS StockProducto21,
       (SELECT COUNT(*) FROM lab.AuditoriaPrecios)                             AS FilasAuditoria,
       (SELECT COUNT(*) FROM Pedidos WHERE Estado = N'Cancelado')              AS PedidosCancelados,
       (SELECT COUNT(*) FROM Productos WHERE CodigoProducto IN ('LIB-005', 'ILUS-005')) AS ProductosDelMerge;
GO


/* ************************************************************************
   PARTE 4 · EL CAMINO DE ERROR
   ************************************************************************ */
-- 4.1 Pedir 999 unidades del producto 14: el procedimiento lanza 50001 --- [Ej. 71/72]
DECLARE @Pedido INT;
BEGIN TRY
    EXEC lab.usp_RegistrarPedido @ClienteID = 7, @SucursalID = 8,
                                 @ProductoID = 14, @Cantidad = 999,
                                 @PedidoID = @Pedido OUTPUT;
    PRINT 'No debería llegar aquí';
END TRY
BEGIN CATCH
    SELECT N'4.1' AS Paso,
           ERROR_NUMBER()    AS Numero,                                  -- 50001
           ERROR_LINE()      AS Linea,
           ERROR_PROCEDURE() AS Procedimiento,
           ERROR_MESSAGE()   AS Mensaje,
           @@TRANCOUNT       AS TransaccionesAbiertas;                   -- 0: el procedimiento ya hizo ROLLBACK
END CATCH;
GO

-- 4.2 Un error de la base (CHECK Cantidad > 0) dentro de TRY…CATCH ------ [Ej. 71]
BEGIN TRY
    BEGIN TRAN;
        INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
        VALUES (1, 30, 0, 10);                                           -- viola CHECK (Cantidad > 0)
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    SELECT N'4.2' AS Paso, ERROR_NUMBER() AS Numero,                     -- 547 = conflicto con una restricción
           ERROR_LINE() AS Linea, ERROR_MESSAGE() AS Mensaje;
END CATCH;
GO


/* ************************************************************************
   PARTE 5 · LIMPIEZA (comenta esta parte si quieres conservar los objetos)
   ************************************************************************ */
DROP TRIGGER   IF EXISTS dbo.trg_Integrador_DescontarStock;              -- los triggers PRIMERO: afectan a otros ejercicios
DROP TRIGGER   IF EXISTS dbo.trg_Integrador_AuditoriaPrecios;
DROP INDEX     IF EXISTS IX_Integrador_Pedidos_Cliente_Fecha ON dbo.Pedidos;
DROP INDEX     IF EXISTS IX_Integrador_Pedidos_EnProceso     ON dbo.Pedidos;
DROP PROCEDURE IF EXISTS lab.usp_BuscarPedidos, lab.usp_RegistrarPedido, lab.usp_ResumenCliente;
DROP FUNCTION  IF EXISTS lab.fn_PedidosCliente, lab.fn_TotalCliente;
DROP VIEW      IF EXISTS lab.vw_VentasDetalle;
DROP TABLE     IF EXISTS lab.AuditoriaPrecios;
DROP SCHEMA    IF EXISTS lab;
GO

/* ------------------------------------------------------------------------
   Para pensar:
   1) En usp_RegistrarPedido quita el WITH (UPDLOCK, HOLDLOCK). ¿Qué podría
      pasar si dos cajeros venden la última unidad al mismo tiempo?
      (lo resuelves de otra forma en el Ej. 95)
   2) En 3.2 quita el "INTO @Cambios" del OUTPUT. ¿Qué error da y por qué?
      (pista: hay un trigger en Productos)
   3) En 4.1, ¿por qué @@TRANCOUNT vale 0 dentro del CATCH? ¿Qué hace
      XACT_ABORT ON si el error ocurre a mitad del procedimiento?
   4) En usp_BuscarPedidos, ¿qué pasaría si en vez de parámetros armaras
      el WHERE con  ' AND p.Estado = ''' + @Estado + '''' ?
      Prueba con @Estado = N'x'' OR 1=1 --'. (pista: Ej. 79)
   5) Ejecuta la consulta de 2.7 antes y después de crear el índice y compara
      las "logical reads". (pista: Ej. 80)
   6) Después de correr el script, inserta un pedido a mano: ¿qué PedidoID
      recibe? ROLLBACK deshace los datos, pero NO devuelve los valores de
      IDENTITY que se consumieron. (pista: Ej. 70)
   ------------------------------------------------------------------------ */
