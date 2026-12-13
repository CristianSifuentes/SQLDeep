/* ========================================================================
   Ejercicio 77 · Nivel Experto · Recalcular totales
   ========================================================================

   Enunciado:
     1) Escribe una consulta que detecte los pedidos cuyo Total no coincide
     con la suma de su detalle. 2) Simula un error sumando 100 al total del
     pedido 5 y vuelve a detectar. 3) Corrige todos los totales con un UPDATE
     con JOIN y muestra cuántas filas se corrigieron.

   Conceptos: UPDATE … FROM · @@ROWCOUNT · validación

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - @@ROWCOUNT → GET DIAGNOSTICS v_filas = ROW_COUNT; (o la variable FOUND)
       dentro de PL/pgSQL.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 77
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


