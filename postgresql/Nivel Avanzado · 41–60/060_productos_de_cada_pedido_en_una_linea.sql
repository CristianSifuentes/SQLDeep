/* ========================================================================
   Ejercicio 60 · Nivel Avanzado · Productos de cada pedido en una línea
   ========================================================================

   Enunciado:
     Para los primeros 10 pedidos (por ID), muestra en una sola columna la
     lista de productos separados por coma, en orden alfabético.

   Conceptos: STRING_AGG

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - STRING_AGG(x, ', ') WITHIN GROUP (ORDER BY x) → STRING_AGG(x, ', '
       ORDER BY x).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 60
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


