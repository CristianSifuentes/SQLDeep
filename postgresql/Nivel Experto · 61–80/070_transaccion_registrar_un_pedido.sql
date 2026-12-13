/* ========================================================================
   Ejercicio 70 · Nivel Experto · Transacción: registrar un pedido
   ========================================================================

   Enunciado:
     En una transacción, registra un pedido nuevo del cliente 7 en la sucursal
     8, atendido por un empleado de esa sucursal, con estado 'En proceso'.
     Agrega 2 unidades del producto 21 y 3 del 23 al precio actual, descuenta
     el stock y actualiza el total del pedido. Muestra el pedido y su detalle.

   Conceptos: BEGIN TRAN · SCOPE_IDENTITY · COMMIT

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.
     - BEGIN TRAN / COMMIT / ROLLBACK → BEGIN; … COMMIT; o ROLLBACK;
     - SCOPE_IDENTITY() → INSERT … RETURNING pedidoid INTO v_pedido_id;
     - SYSDATETIME() → NOW() o LOCALTIMESTAMP.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 70
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


