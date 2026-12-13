/* ========================================================================
   Ejercicio 72 · Nivel Experto · Procedimiento transaccional robusto
   ========================================================================

   Enunciado:
     Crea dbo.usp_CrearPedido (@ClienteID, @SucursalID, @EmpleadoID,
     @ProductoID, @Cantidad, @PedidoID OUTPUT). Debe descontar stock solo si
     alcanza y lanzar el error 50001 con THROW si no alcanza. Usa XACT_ABORT,
     TRY…CATCH y ROLLBACK. Pruébalo con una compra válida (producto 21, 1
     unidad) y una inválida (producto 14, 999 unidades).

   Conceptos: THROW · XACT_ABORT · patrón de transacción

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - Un PROCEDURE de PostgreSQL no devuelve resultados como un SELECT: para
       devolver filas crea una FUNCTION … RETURNS TABLE. CREATE PROCEDURE se
       ejecuta con CALL y sirve para lógica con COMMIT/ROLLBACK.
     - Parámetros OUTPUT → parámetros OUT o INOUT en la función o el
       procedimiento.
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.
     - BEGIN TRAN / COMMIT / ROLLBACK → BEGIN; … COMMIT; o ROLLBACK;
     - SCOPE_IDENTITY() → INSERT … RETURNING pedidoid INTO v_pedido_id;
     - TRY…CATCH → bloque PL/pgSQL BEGIN … EXCEPTION WHEN OTHERS THEN … END;
       con SQLSTATE y SQLERRM en lugar de ERROR_NUMBER() y ERROR_MESSAGE().
       Ojo: 547 en SQL Server = SQLSTATE 23514 (CHECK) o 23503 (FK); 2627 =
       23505 (UNIQUE).
     - THROW 50001, 'mensaje', 1 → RAISE EXCEPTION 'mensaje' USING ERRCODE =
       'P0001';
     - SET XACT_ABORT ON no existe ni hace falta: en PostgreSQL cualquier
       error deja la transacción abortada hasta el ROLLBACK.
     - @@ROWCOUNT → GET DIAGNOSTICS v_filas = ROW_COUNT; (o la variable FOUND)
       dentro de PL/pgSQL.
     - SYSDATETIME() → NOW() o LOCALTIMESTAMP.
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 72
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


