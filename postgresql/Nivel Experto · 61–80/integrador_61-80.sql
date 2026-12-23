/* ========================================================================
   Integrador · Nivel Experto · Ejercicios 61–80 · PostgreSQL
   ========================================================================

   Escenario de negocio:
     "Montemos un mini módulo de ventas: una vista de ventas, funciones
      para consultar clientes, un procedimiento que registre pedidos de
      forma segura (valida stock, bloquea la fila y devuelve el ID), un
      buscador con filtros opcionales, auditoría de precios y los índices
      que necesita la consulta más frecuente. Después lo usamos todo y
      dejamos la base como estaba."

   Versión PostgreSQL de sqlserver/Nivel Experto · 61–80/integrador_61-80.sql.
   Es un script por partes; ejecútalo completo con:
       psql -d musa -f "postgresql/Nivel Experto · 61–80/integrador_61-80.sql"
   (en pgAdmin/DBeaver ejecútalo por partes: solo muestran el último resultado)

     Parte 1 · Crear los objetos (esquema lab, para no mezclarlos con public)
     Parte 2 · Usarlos en modo lectura (no cambia datos)
     Parte 3 · Usarlos escribiendo datos, dentro de BEGIN; … ROLLBACK;
     Parte 4 · Probar el camino de error (EXCEPTION = TRY…CATCH)
     Parte 5 · Limpieza: borra todo lo creado

   Las grandes diferencias con T-SQL (marcadas con "PG:"):
     - Variables, IF, WHILE y manejo de errores solo existen dentro de
       PL/pgSQL: en un bloque DO $$ … $$ o en una función/procedimiento.
       Un DO no devuelve filas: se informa con RAISE NOTICE (= PRINT).
     - Un PROCEDURE no devuelve un SELECT; devuelve sus parámetros INOUT/OUT.
       Para devolver filas se usa FUNCTION … RETURNS TABLE.
     - Un trigger son DOS objetos: una función RETURNS trigger + CREATE TRIGGER.
       Las tablas inserted/deleted se piden con REFERENCING NEW/OLD TABLE.
     - SCOPE_IDENTITY() -> INSERT … RETURNING; OUTPUT -> RETURNING;
       @@ROWCOUNT -> GET DIAGNOSTICS / FOUND; THROW -> RAISE EXCEPTION;
       sp_executesql -> EXECUTE … USING; #temporal -> CREATE TEMP TABLE.
     - No hay XACT_ABORT: en PostgreSQL CUALQUIER error ya aborta la
       transacción completa hasta el ROLLBACK.

   ⚠ Si tienes creado el trigger de tu Ej. 73, bórralo antes: con los dos
     activos el stock se descontaría dos veces.

   Cada línea marcada con [Ej. N] usa un concepto del ejercicio N:
    61  CREATE VIEW                   71  TRY…CATCH -> EXCEPTION
    62  Función escalar               72  THROW -> RAISE · patrón de transacción
    63  Función de tabla + LATERAL    73  Trigger AFTER INSERT (inserted)
    64  Parámetro opcional (DEFAULT)  74  Trigger de auditoría (inserted/deleted)
    65  Parámetros OUT / INOUT        75  UPDATE con JOIN + RETURNING
    66  Tabla temporal                76  MERGE · merge_action()
    67  "Variable de tabla"           77  UPDATE … FROM · filas afectadas
    68  DECLARE · IF…ELSE · NOTICE    78  DELETE … USING · orden por FK
    69  WHILE                         79  EXECUTE … USING (SQL dinámico seguro)
    70  Transacción · RETURNING       80  Índice compuesto · INCLUDE · parcial
   ======================================================================== */
-- Conéctate a la base musa (psql -d musa).
SET client_min_messages = notice;


/* ************************************************************************
   PARTE 1 · CREAR LOS OBJETOS
   ************************************************************************ */
CREATE SCHEMA IF NOT EXISTS lab;                                         -- PG: IF NOT EXISTS, sin EXEC

-- 1.1 Vista: una fila por línea vendida ---------------------------------- [Ej. 61]
CREATE OR REPLACE VIEW lab.vw_VentasDetalle AS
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
JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID;

-- 1.2 Función escalar: total gastado por un cliente --------------------- [Ej. 62]
CREATE OR REPLACE FUNCTION lab.fn_TotalCliente (p_cliente_id INT)
RETURNS NUMERIC(12,2)
LANGUAGE sql STABLE                                                      -- PG: una función de solo SQL; STABLE = no
AS $$                                                                    --     modifica datos (el planificador lo aprovecha)
    SELECT COALESCE(SUM(p.Total), 0)                                     -- 0 (no NULL) si no tiene pedidos
    FROM Pedidos p
    WHERE p.ClienteID = p_cliente_id
      AND p.Estado <> 'Cancelado';
$$;

-- 1.3 Función de tabla: pedidos de un cliente entre fechas -------------- [Ej. 63]
CREATE OR REPLACE FUNCTION lab.fn_PedidosCliente (p_cliente_id INT, p_desde DATE, p_hasta DATE)
RETURNS TABLE (PedidoID INT, FechaPedido TIMESTAMP(0), Estado VARCHAR(20), Total NUMERIC(12,2), SucursalID INT)
LANGUAGE sql STABLE
AS $$
    SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total, p.SucursalID
    FROM Pedidos p
    WHERE p.ClienteID   = p_cliente_id
      AND p.FechaPedido >= p_desde
      AND p.FechaPedido <  p_hasta + 1;                                  -- PG: DATE + 1 = día siguiente
$$;

-- 1.4 Procedimiento con parámetros OUT ---------------------------------- [Ej. 65]
CREATE OR REPLACE PROCEDURE lab.usp_ResumenCliente (
    p_cliente_id      INT,
    OUT p_num_pedidos   INT,                                             -- PG 14+: OUT en procedimientos
    OUT p_total_gastado NUMERIC(12,2),
    OUT p_ultimo_pedido TIMESTAMP(0))
LANGUAGE plpgsql
AS $$
BEGIN
    SELECT COUNT(*), MAX(p.FechaPedido)
      INTO p_num_pedidos, p_ultimo_pedido                                -- SELECT … INTO = asignar a variables
    FROM Pedidos p
    WHERE p.ClienteID = p_cliente_id
      AND p.Estado <> 'Cancelado';

    p_total_gastado := lab.fn_TotalCliente(p_cliente_id);                -- [Ej. 62] reutiliza la función escalar
END;
$$;

-- 1.5 Tabla de auditoría + trigger AFTER UPDATE en Productos ------------ [Ej. 74]
CREATE TABLE IF NOT EXISTS lab.AuditoriaPrecios (
    AuditoriaID    INT GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    ProductoID     INT           NOT NULL,
    PrecioAnterior NUMERIC(10,2) NOT NULL,
    PrecioNuevo    NUMERIC(10,2) NOT NULL,
    Usuario        TEXT          NOT NULL DEFAULT current_user,          -- SUSER_SNAME()
    Fecha          TIMESTAMP(0)  NOT NULL DEFAULT LOCALTIMESTAMP         -- SYSDATETIME()
);

CREATE OR REPLACE FUNCTION lab.trg_fn_AuditoriaPrecios()                 -- PG: 1) la función del trigger …
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO lab.AuditoriaPrecios (ProductoID, PrecioAnterior, PrecioNuevo)
    SELECT d.ProductoID, d.Precio, i.Precio
    FROM inserted i                                                      -- inserted = cómo quedó la fila
    JOIN deleted  d ON d.ProductoID = i.ProductoID                       -- deleted  = cómo estaba antes
    WHERE i.Precio <> d.Precio;                                          -- solo si cambió el PRECIO (no el stock)
    RETURN NULL;                                                         -- en un trigger AFTER se ignora
END;
$$;

DROP TRIGGER IF EXISTS trg_Integrador_AuditoriaPrecios ON Productos;
CREATE TRIGGER trg_Integrador_AuditoriaPrecios                           -- PG: 2) … y el trigger que la llama
AFTER UPDATE ON Productos
REFERENCING OLD TABLE AS deleted NEW TABLE AS inserted                   -- PG: así se piden inserted/deleted
FOR EACH STATEMENT                                                       -- una vez por sentencia (como SQL Server)
EXECUTE FUNCTION lab.trg_fn_AuditoriaPrecios();

-- 1.6 Trigger AFTER INSERT en DetallePedidos: descuenta stock ----------- [Ej. 73]
CREATE OR REPLACE FUNCTION lab.trg_fn_DescontarStock()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE Productos pr
       SET Stock = pr.Stock - x.Unidades
    FROM (SELECT ProductoID, SUM(Cantidad) AS Unidades                   -- agrupa: funciona aunque se inserten
          FROM inserted                                                  -- VARIAS filas en una sola sentencia
          GROUP BY ProductoID) AS x
    WHERE x.ProductoID = pr.ProductoID;
    -- Si el stock quedara negativo, el CHECK (Stock >= 0) de Productos
    -- hace fallar la sentencia y la transacción se aborta.
    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_Integrador_DescontarStock ON DetallePedidos;
CREATE TRIGGER trg_Integrador_DescontarStock
AFTER INSERT ON DetallePedidos
REFERENCING NEW TABLE AS inserted
FOR EACH STATEMENT
EXECUTE FUNCTION lab.trg_fn_DescontarStock();

-- 1.7 Procedimiento: registrar un pedido -------------------------------- [Ej. 64/65/68/70/72/77]
-- PG: un CALL ya es atómico (si algo falla, se deshace todo lo que hizo).
--     El COMMIT lo decide quien llama, por eso aquí no hay BEGIN TRAN.
CREATE OR REPLACE PROCEDURE lab.usp_RegistrarPedido (
    p_cliente_id  INT,
    p_sucursal_id INT,
    p_producto_id INT,
    p_cantidad    INT,
    INOUT p_pedido_id INT DEFAULT NULL,                                  -- [Ej. 65] devuelve el ID creado
    p_empleado_id INT DEFAULT NULL)                                      -- [Ej. 64] opcional: si no viene, se elige uno
LANGUAGE plpgsql
AS $$
DECLARE                                                                  -- [Ej. 68] DECLARE (sin @)
    v_stock  INT;
    v_precio NUMERIC(10,2);
    v_filas  INT;
BEGIN
    IF p_empleado_id IS NULL THEN                                        -- [Ej. 68] IF … THEN … END IF
        SELECT e.EmpleadoID INTO p_empleado_id
        FROM Empleados e
        WHERE e.SucursalID = p_sucursal_id AND e.Activo
        ORDER BY e.FechaIngreso
        LIMIT 1;
    END IF;

    SELECT pr.Stock, pr.Precio INTO v_stock, v_precio
    FROM Productos pr
    WHERE pr.ProductoID = p_producto_id
    FOR UPDATE;                                                          -- bloquea la fila hasta el COMMIT (= UPDLOCK)

    IF NOT FOUND THEN                                                    -- FOUND: ¿el último SELECT trajo filas?
        RAISE EXCEPTION 'El producto % no existe.', p_producto_id
              USING ERRCODE = 'P0001';
    ELSIF v_stock < p_cantidad THEN                                      -- [Ej. 68] ELSIF (no ELSE IF)
        RAISE EXCEPTION 'Stock insuficiente para el producto %: hay %, se piden %.',
              p_producto_id, v_stock, p_cantidad
              USING ERRCODE = '50001';                                   -- [Ej. 72] THROW 50001 -> RAISE con SQLSTATE propio
    END IF;

    INSERT INTO Pedidos (ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total)
    VALUES (p_cliente_id, p_sucursal_id, p_empleado_id, LOCALTIMESTAMP(0), 'En proceso', 0)
    RETURNING PedidoID INTO p_pedido_id;                                 -- [Ej. 70] = SCOPE_IDENTITY()

    INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
    VALUES (p_pedido_id, p_producto_id, p_cantidad, v_precio);           -- [Ej. 73] aquí dispara el trigger de stock

    UPDATE Pedidos p                                                     -- [Ej. 77] UPDATE … FROM: total = suma del detalle
       SET Total = x.Suma
    FROM (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS Suma
          FROM DetallePedidos
          WHERE PedidoID = p_pedido_id
          GROUP BY PedidoID) AS x
    WHERE x.PedidoID = p.PedidoID;
    GET DIAGNOSTICS v_filas = ROW_COUNT;                                 -- [Ej. 77] = @@ROWCOUNT
    RAISE NOTICE 'Pedido % registrado (% fila de total actualizada).', p_pedido_id, v_filas;
END;
$$;

-- 1.8 Buscador con filtros opcionales y SQL dinámico seguro ------------- [Ej. 64/79]
CREATE OR REPLACE FUNCTION lab.fn_BuscarPedidos (
    p_estado      VARCHAR(20) DEFAULT NULL,
    p_sucursal_id INT         DEFAULT NULL,
    p_desde       DATE        DEFAULT NULL)
RETURNS TABLE (PedidoID INT, FechaPedido TIMESTAMP(0), Estado VARCHAR(20), SucursalID INT, Total NUMERIC(12,2))
LANGUAGE plpgsql STABLE
AS $$
DECLARE
    v_sql TEXT := 'SELECT p.PedidoID, p.FechaPedido, p.Estado, p.SucursalID, p.Total
FROM Pedidos p
WHERE TRUE';
BEGIN
    -- Solo se agregan los filtros que vienen con valor. Los VALORES nunca se
    -- concatenan: viajan como parámetros $1, $2, $3 -> sin SQL injection.
    IF p_estado      IS NOT NULL THEN v_sql := v_sql || ' AND p.Estado = $1';      END IF;
    IF p_sucursal_id IS NOT NULL THEN v_sql := v_sql || ' AND p.SucursalID = $2';  END IF;
    IF p_desde       IS NOT NULL THEN v_sql := v_sql || ' AND p.FechaPedido >= $3'; END IF;
    v_sql := v_sql || ' ORDER BY p.FechaPedido DESC';

    RAISE NOTICE 'SQL armado: %', v_sql;                                 -- = PRINT @sql
    RETURN QUERY EXECUTE v_sql USING p_estado, p_sucursal_id, p_desde;   -- [Ej. 79] = sp_executesql con parámetros
END;
$$;

-- 1.9 Índices para la consulta más frecuente ---------------------------- [Ej. 80]
DROP INDEX IF EXISTS ix_integrador_pedidos_cliente_fecha;
DROP INDEX IF EXISTS ix_integrador_pedidos_enproceso;
CREATE INDEX ix_integrador_pedidos_cliente_fecha
    ON Pedidos (ClienteID, FechaPedido)                                  -- igualdad primero, rango después
    INCLUDE (Estado, Total, SucursalID);                                 -- cubre el SELECT (index-only scan)
CREATE INDEX ix_integrador_pedidos_enproceso
    ON Pedidos (FechaPedido)
    INCLUDE (ClienteID, Total)
    WHERE Estado = 'En proceso';                                         -- PG: "índice parcial" = índice filtrado
ANALYZE Pedidos;                                                         -- estadísticas al día para el planificador


/* ************************************************************************
   PARTE 2 · USARLOS EN MODO LECTURA
   ************************************************************************ */

-- 2.1 Vista + tabla temporal + función escalar: segmentar clientes 2024 - [Ej. 61/62/66]
DROP TABLE IF EXISTS gasto2024;
CREATE TEMP TABLE gasto2024 AS                                           -- [Ej. 66] PG: CREATE TEMP TABLE … AS = SELECT INTO #t
SELECT v.ClienteID,
       v.Cliente,
       COUNT(DISTINCT v.PedidoID) AS Pedidos,
       SUM(v.Subtotal)            AS Gasto2024
FROM lab.vw_VentasDetalle v                                              -- [Ej. 61] la vista se usa como una tabla
WHERE v.FechaPedido >= '2024-01-01' AND v.FechaPedido < '2025-01-01'
  AND v.Estado <> 'Cancelado'
GROUP BY v.ClienteID, v.Cliente;

CREATE INDEX ix_gasto ON gasto2024 (Gasto2024 DESC);                     -- [Ej. 66] también admite índices

SELECT g.Cliente, g.Pedidos, g.Gasto2024,
       lab.fn_TotalCliente(g.ClienteID)            AS GastoHistorico,    -- [Ej. 62] función escalar fila por fila
       CASE WHEN g.Gasto2024 >= 3000 THEN 'Alto'
            WHEN g.Gasto2024 >= 1000 THEN 'Medio'
            ELSE 'Bajo' END                        AS Segmento
FROM gasto2024 g
ORDER BY g.Gasto2024 DESC
LIMIT 10;

-- 2.2 "Variable de tabla": top 10 vendidos y cuáles reponer ------------- [Ej. 67]
-- PG: no hay DECLARE @t TABLE. Lo más parecido es una CTE MATERIALIZED
--     (se calcula una vez y se reutiliza) o una TEMP TABLE.
WITH Top10 AS MATERIALIZED (
    SELECT d.ProductoID, SUM(d.Cantidad) AS Unidades
    FROM DetallePedidos d
    GROUP BY d.ProductoID
    ORDER BY Unidades DESC
    LIMIT 10
)
SELECT pr.NombreProducto, t.Unidades AS VendidasHistorico, pr.Stock,
       CASE WHEN pr.Stock < t.Unidades THEN 'Reponer' ELSE 'OK' END AS Accion
FROM Top10 t
JOIN Productos pr ON pr.ProductoID = t.ProductoID
ORDER BY t.Unidades DESC;

-- 2.3 Variables + IF…ELSE + RAISE NOTICE ------------------------------- [Ej. 68]
DO $$
DECLARE
    v_producto_id INT := 14;                                             -- PG: := en vez de SET/=
    v_nombre      VARCHAR(120);
    v_stock       INT;
BEGIN
    SELECT NombreProducto, Stock INTO v_nombre, v_stock
    FROM Productos WHERE ProductoID = v_producto_id;

    IF v_nombre IS NULL THEN
        RAISE NOTICE 'No existe';                                        -- PG: RAISE NOTICE = PRINT
    ELSIF v_stock < 20 THEN
        RAISE NOTICE 'Reponer: % (stock %)', v_nombre, v_stock;          -- cada % se reemplaza por un valor
    ELSE
        RAISE NOTICE 'OK: %', v_nombre;
    END IF;
END;
$$;

-- 2.4 WHILE: calendario de 2024 + ventas de la Sucursal La Paz ----------- [Ej. 69]
DROP TABLE IF EXISTS meses;
CREATE TEMP TABLE meses (Inicio DATE PRIMARY KEY);
DO $$
DECLARE v_m DATE := DATE '2024-01-01';
BEGIN
    WHILE v_m < DATE '2025-01-01' LOOP                                   -- PG: WHILE … LOOP … END LOOP
        INSERT INTO meses VALUES (v_m);
        v_m := v_m + INTERVAL '1 month';
    END LOOP;
END;
$$;
-- (Más simple en PostgreSQL: SELECT generate_series('2024-01-01'::date, '2024-12-01', '1 month'))

SELECT TO_CHAR(m.Inicio, 'YYYY-MM')    AS Mes,
       COUNT(DISTINCT v.PedidoID)      AS Pedidos,                       -- 0 en los meses sin ventas …
       COALESCE(SUM(v.Subtotal), 0)    AS Ventas                         -- … gracias al LEFT JOIN al calendario
FROM meses m
LEFT JOIN lab.vw_VentasDetalle v
       ON v.FechaPedido >= m.Inicio
      AND v.FechaPedido <  m.Inicio + INTERVAL '1 month'
      AND v.SucursalID = 16
      AND v.Estado <> 'Cancelado'
GROUP BY m.Inicio
ORDER BY m.Inicio;

-- 2.5 Función de tabla sola y con LATERAL ------------------------------- [Ej. 63]
SELECT * FROM lab.fn_PedidosCliente(81, '2024-01-01', '2024-12-31');

SELECT CONCAT(c.Nombre, ' ', c.Apellido) AS Cliente, f.*
FROM Clientes c
JOIN TiposCliente tc ON tc.TipoClienteID = c.TipoClienteID
CROSS JOIN LATERAL lab.fn_PedidosCliente(c.ClienteID, '2024-12-01', '2024-12-31') AS f  -- PG: CROSS APPLY
WHERE tc.NombreTipo = 'Corporativo'
ORDER BY f.FechaPedido;

-- 2.6 Procedimiento con parámetros OUT ---------------------------------- [Ej. 65]
CALL lab.usp_ResumenCliente(33, NULL, NULL, NULL);                       -- PG: los OUT se pasan como NULL y
                                                                         --     CALL los devuelve como una fila
-- 2.7 Buscador dinámico + índices --------------------------------------- [Ej. 79/80]
SELECT * FROM lab.fn_BuscarPedidos(p_estado => 'Enviado', p_desde => '2024-10-01');  -- sin sucursal: no entra al WHERE

SET enable_seqscan = off;                                                -- con 200 filas el planificador preferiría
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF)                                    -- leer la tabla entera; así vemos el índice
SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total                      -- PG: = SET STATISTICS IO ON
FROM Pedidos p
WHERE p.ClienteID = 81
  AND p.FechaPedido >= '2024-01-01' AND p.FechaPedido < '2025-01-01';
RESET enable_seqscan;

SELECT indexname AS Indice, indexdef AS Definicion                       -- PG: = sys.indexes
FROM pg_indexes
WHERE tablename = 'pedidos'
ORDER BY indexname;


/* ************************************************************************
   PARTE 3 · ESCRIBIR DATOS (todo dentro de una transacción que se deshace)
   ************************************************************************ */
BEGIN;                                                                   -- [Ej. 70] PG: BEGIN = BEGIN TRAN

-- 3.1 Registrar un pedido con el procedimiento ------------------------ [Ej. 64/65/70/73]
SELECT '3.1 stock antes' AS Paso, Stock FROM Productos WHERE ProductoID = 21;

CALL lab.usp_RegistrarPedido(p_cliente_id  => 7,  p_sucursal_id => 8,   -- notación con nombre; sin p_empleado_id:
                             p_producto_id => 21, p_cantidad    => 2);  -- lo elige el procedimiento

SELECT '3.1 pedido nuevo' AS Paso, f.*,
       (SELECT Stock FROM Productos WHERE ProductoID = 21) AS StockDespues   -- el trigger lo descontó
FROM lab.fn_PedidosCliente(7, CURRENT_DATE, CURRENT_DATE) f;

-- 3.2 Subir 5 % Materiales de Arte, ver antes/después y la auditoría -- [Ej. 74/75]
WITH Antes AS (                                                          -- PG 17: RETURNING solo ve el valor NUEVO;
    SELECT pr.ProductoID, pr.Precio                                      -- el anterior se toma de una CTE (que ve los
    FROM Productos pr                                                    -- datos ANTES del UPDATE). En PG 18:
    JOIN Categorias ca ON ca.CategoriaID = pr.CategoriaID                -- RETURNING old.Precio, new.Precio
    WHERE ca.NombreCategoria = 'Materiales de Arte'
),
Cambio AS (
    UPDATE Productos pr
       SET Precio = ROUND(pr.Precio * 1.05, 2)
    FROM Categorias ca                                                   -- [Ej. 75] PG: UPDATE … FROM = UPDATE con JOIN
    WHERE ca.CategoriaID = pr.CategoriaID
      AND ca.NombreCategoria = 'Materiales de Arte'
    RETURNING pr.ProductoID, pr.NombreProducto, pr.Precio AS PrecioDespues   -- [Ej. 75] RETURNING = OUTPUT inserted
)
SELECT '3.2 RETURNING' AS Paso, c.ProductoID, c.NombreProducto,
       a.Precio AS PrecioAntes, c.PrecioDespues
FROM Cambio c
JOIN Antes a ON a.ProductoID = c.ProductoID
ORDER BY c.ProductoID;

SELECT '3.2 auditoría' AS Paso, * FROM lab.AuditoriaPrecios ORDER BY ProductoID;   -- [Ej. 74] la llenó el trigger

-- 3.3 MERGE desde una tabla de staging ------------------------------- [Ej. 76]
DROP TABLE IF EXISTS staging;
CREATE TEMP TABLE staging (CodigoProducto VARCHAR(20), NombreProducto VARCHAR(120),
                           CategoriaID INT, Precio NUMERIC(10,2), Stock INT);
INSERT INTO staging VALUES
    ('PINT-002', NULL,                            1, 359.99,  50),
    ('LIB-005',  'Guayasamín - Obra Esencial',    6,  19.99, 120),
    ('ILUS-005', 'Lámina Colibríes de Colombia',  8,  29.99,  80);

MERGE INTO Productos AS t                                                -- PG 15+: MERGE
USING staging AS s
   ON t.CodigoProducto = s.CodigoProducto
WHEN MATCHED THEN                                                        -- ya existe -> actualizar
    UPDATE SET Precio = s.Precio, Stock = s.Stock
WHEN NOT MATCHED THEN                                                    -- no existe -> insertar
    INSERT (CodigoProducto, NombreProducto, CategoriaID, Precio, Stock)
    VALUES (s.CodigoProducto, s.NombreProducto, s.CategoriaID, s.Precio, s.Stock)
RETURNING merge_action() AS Accion,                                      -- [Ej. 76] PG 17: merge_action() = $action
          t.CodigoProducto, t.NombreProducto, t.Precio AS PrecioDespues;
-- (La forma clásica en PostgreSQL: INSERT … ON CONFLICT (CodigoProducto) DO UPDATE SET …)

-- 3.4 Validar totales: simular un error y corregirlo ----------------- [Ej. 77]
UPDATE Pedidos SET Total = Total + 100 WHERE PedidoID = 5;               -- el "error" simulado

SELECT '3.4 descuadrados' AS Paso, p.PedidoID, p.Total, x.SumaDetalle,
       p.Total - x.SumaDetalle AS Diferencia
FROM Pedidos p
JOIN (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS SumaDetalle
      FROM DetallePedidos GROUP BY PedidoID) AS x
  ON x.PedidoID = p.PedidoID
WHERE p.Total <> x.SumaDetalle;

WITH Corregidos AS (
    UPDATE Pedidos p
       SET Total = x.SumaDetalle
    FROM (SELECT PedidoID, SUM(Cantidad * PrecioUnitario) AS SumaDetalle
          FROM DetallePedidos GROUP BY PedidoID) AS x
    WHERE x.PedidoID = p.PedidoID
      AND p.Total <> x.SumaDetalle
    RETURNING p.PedidoID
)
SELECT '3.4 totales corregidos' AS Paso, COUNT(*) AS Filas FROM Corregidos;  -- [Ej. 77] PG: contar el RETURNING = @@ROWCOUNT

-- 3.5 Borrar los cancelados respetando las FK ------------------------- [Ej. 78]
WITH Borradas AS (
    DELETE FROM DetallePedidos d                                         -- primero los HIJOS (DetallePedidos) …
    USING Pedidos p                                                      -- PG: DELETE … USING = DELETE con JOIN
    WHERE p.PedidoID = d.PedidoID
      AND p.Estado = 'Cancelado'
    RETURNING d.DetalleID
)
SELECT '3.5 líneas de detalle borradas' AS Paso, COUNT(*) AS Filas FROM Borradas;

WITH Borrados AS (
    DELETE FROM Pedidos WHERE Estado = 'Cancelado'                       -- … después los PADRES (Pedidos)
    RETURNING PedidoID
)
SELECT '3.5 pedidos borrados' AS Paso, COUNT(*) AS Filas FROM Borrados;

ROLLBACK;                                                                -- práctica: deshace TODO lo de la Parte 3

-- Comprobación: nada de la Parte 3 quedó guardado
SELECT (SELECT Stock FROM Productos WHERE ProductoID = 21)                       AS StockProducto21,
       (SELECT COUNT(*) FROM lab.AuditoriaPrecios)                                AS FilasAuditoria,
       (SELECT COUNT(*) FROM Pedidos WHERE Estado = 'Cancelado')                  AS PedidosCancelados,
       (SELECT COUNT(*) FROM Productos WHERE CodigoProducto IN ('LIB-005', 'ILUS-005')) AS ProductosDelMerge;


/* ************************************************************************
   PARTE 4 · EL CAMINO DE ERROR
   ************************************************************************ */
-- 4.1 Pedir 999 unidades del producto 14: el procedimiento lanza 50001 --- [Ej. 71/72]
DO $$
DECLARE
    v_pedido   INT;
    v_contexto TEXT;
BEGIN
    CALL lab.usp_RegistrarPedido(7, 8, 14, 999, v_pedido);
    RAISE NOTICE 'No debería llegar aquí';
EXCEPTION WHEN OTHERS THEN                                               -- PG: EXCEPTION = BEGIN CATCH
    GET STACKED DIAGNOSTICS v_contexto = PG_EXCEPTION_CONTEXT;           -- ≈ ERROR_PROCEDURE() + ERROR_LINE()
    RAISE NOTICE '4.1 SQLSTATE: %  |  Mensaje: %', SQLSTATE, SQLERRM;    -- = ERROR_NUMBER() / ERROR_MESSAGE()
    RAISE NOTICE '4.1 Dónde: %', v_contexto;
    -- Al entrar al EXCEPTION, PostgreSQL ya deshizo todo lo del bloque BEGIN.
END;
$$;

-- 4.2 Un error de la base (CHECK Cantidad > 0) -------------------------- [Ej. 71]
DO $$
BEGIN
    INSERT INTO DetallePedidos (PedidoID, ProductoID, Cantidad, PrecioUnitario)
    VALUES (1, 30, 0, 10);                                               -- viola CHECK (Cantidad > 0)
EXCEPTION
    WHEN check_violation THEN                                            -- PG: se puede atrapar por NOMBRE (23514)
        RAISE NOTICE '4.2 CHECK violado (SQLSTATE %): %', SQLSTATE, SQLERRM;
END;
$$;


/* ************************************************************************
   PARTE 5 · LIMPIEZA (comenta esta parte si quieres conservar los objetos)
   ************************************************************************ */
DROP TRIGGER  IF EXISTS trg_Integrador_DescontarStock   ON DetallePedidos;   -- los triggers PRIMERO:
DROP TRIGGER  IF EXISTS trg_Integrador_AuditoriaPrecios ON Productos;        -- afectan a otros ejercicios
DROP INDEX    IF EXISTS ix_integrador_pedidos_cliente_fecha;
DROP INDEX    IF EXISTS ix_integrador_pedidos_enproceso;
DROP SCHEMA   IF EXISTS lab CASCADE;                                     -- CASCADE: vista, funciones, procedimientos y tabla
DROP TABLE    IF EXISTS gasto2024, meses, staging;

/* ------------------------------------------------------------------------
   Para pensar:
   1) En usp_RegistrarPedido quita el FOR UPDATE. ¿Qué podría pasar si dos
      cajeros venden la última unidad al mismo tiempo? (Ej. 95)
   2) Dentro de la Parte 3, provoca un error a propósito (por ejemplo
      SELECT 1/0;) y luego intenta otro SELECT. ¿Qué mensaje da PostgreSQL?
      ¿Por qué aquí no hace falta XACT_ABORT?
   3) En 4.1, ¿por qué no hace falta un ROLLBACK dentro del EXCEPTION?
   4) En fn_BuscarPedidos, ¿qué pasaría si armaras el WHERE con
      ' AND p.Estado = ''' || p_estado || '''' ? Prueba con
      p_estado => 'x'' OR TRUE --'. Si necesitas meter un NOMBRE de columna
      o tabla, usa format('%I', nombre). (pista: Ej. 79)
   5) Corre el EXPLAIN de 2.7 sin el SET enable_seqscan = off. Con solo 200
      filas, ¿usa el índice o un "Seq Scan"? ¿Por qué el planificador hace
      bien en ignorarlo con tablas tan chicas? (pista: Ej. 80)
   6) Después de correr el script, inserta un pedido a mano: ¿qué PedidoID
      recibe? ROLLBACK deshace los datos, pero NO devuelve los valores que
      la secuencia del IDENTITY ya entregó. (pista: Ej. 70)
   ------------------------------------------------------------------------ */
