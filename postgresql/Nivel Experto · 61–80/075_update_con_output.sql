/* ========================================================================
   Ejercicio 75 · Nivel Experto · UPDATE con OUTPUT
   ========================================================================

   Enunciado:
     Sube un 10 % el precio de los productos de la categoría 'Ilustración y
     Láminas' y, en la misma sentencia, devuelve el producto, el precio
     anterior y el precio nuevo.

   Conceptos: OUTPUT inserted / deleted · UPDATE con JOIN

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - OUTPUT inserted/deleted → RETURNING (solo ves los valores nuevos; para
       el valor anterior usa UPDATE … FROM con una CTE o un trigger). En MERGE
       (PostgreSQL 17+): RETURNING merge_action(), …

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 75
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


