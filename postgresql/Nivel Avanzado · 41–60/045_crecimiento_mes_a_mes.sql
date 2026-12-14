/* ========================================================================
   Ejercicio 45 · Nivel Avanzado · Crecimiento mes a mes
   ========================================================================

   Enunciado:
     Para 2024, muestra las ventas de cada mes, las del mes anterior y la
     variación porcentual.

   Conceptos: LAG

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - DATEFROMPARTS(a, m, d) → make_date(a, m, d); el primer día del mes →
       date_trunc('month', fecha).
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 45
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


