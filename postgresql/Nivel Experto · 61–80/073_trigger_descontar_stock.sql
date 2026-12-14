/* ========================================================================
   Ejercicio 73 · Nivel Experto · Trigger: descontar stock
   ========================================================================

   Enunciado:
     Crea un trigger AFTER INSERT sobre DetallePedidos que descuente
     automáticamente el stock de los productos insertados. Debe funcionar
     aunque se inserten varias filas a la vez. Pruébalo insertando 3 unidades
     del producto 21 en un pedido que aún no lo tenga, y muestra el stock
     antes y después. Al final, elimina el trigger.

   Conceptos: CREATE TRIGGER · tabla inserted

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - Trigger: primero CREATE FUNCTION … RETURNS trigger, luego CREATE
       TRIGGER … AFTER INSERT ON tabla REFERENCING NEW TABLE AS inserted FOR
       EACH STATEMENT EXECUTE FUNCTION …; (en UPDATE: REFERENCING OLD TABLE AS
       deleted NEW TABLE AS inserted).
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 73
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


