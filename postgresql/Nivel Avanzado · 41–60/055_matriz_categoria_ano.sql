/* ========================================================================
   Ejercicio 55 · Nivel Avanzado · Matriz categoría × año
   ========================================================================

   Enunciado:
     Con PIVOT, muestra una fila por categoría y una columna por año (2023,
     2024) con el importe vendido (sin cancelados).

   Conceptos: PIVOT

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).
     - ISNULL(a, b) → COALESCE(a, b).
     - PIVOT no existe: usa SUM(…) FILTER (WHERE col = valor) por cada
       columna, o crosstab() de la extensión tablefunc.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 55
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


