/* ========================================================================
   Ejercicio 78 · Nivel Experto · Borrado seguro de cancelados
   ========================================================================

   Enunciado:
     Dentro de una transacción, elimina los pedidos cancelados y su detalle
     respetando las FK. Imprime cuántas filas se borraron en cada tabla y
     termina con ROLLBACK (es una práctica: cámbialo a COMMIT solo si estás
     seguro).

   Conceptos: DELETE con JOIN · orden por FK

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - PRINT → RAISE NOTICE 'texto %', variable;
     - BEGIN TRAN / COMMIT / ROLLBACK → BEGIN; … COMMIT; o ROLLBACK;
     - @@ROWCOUNT → GET DIAGNOSTICS v_filas = ROW_COUNT; (o la variable FOUND)
       dentro de PL/pgSQL.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 78
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


