/* ========================================================================
   Ejercicio 84 · Nivel Muy avanzado · Análisis de cohortes
   ========================================================================

   Enunciado:
     Agrupa a los clientes por el trimestre de su primera compra (cohorte) y
     cuenta cuántos de ellos compraron en el trimestre 0, 1, 2… después de esa
     primera compra. Presenta una matriz cohorte × trimestre (T0 a T7).

   Conceptos: Cohortes · DATEDIFF(QUARTER) · PIVOT

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - DATEDIFF(MONTH/QUARTER) no existe: calcula (año*12 + mes) o (año*4 +
       trimestre) con EXTRACT y resta.
     - DATEFROMPARTS(a, m, d) → make_date(a, m, d); el primer día del mes →
       date_trunc('month', fecha).
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).
     - DATEPART(QUARTER, x) → EXTRACT(QUARTER FROM x).
     - PIVOT no existe: usa SUM(…) FILTER (WHERE col = valor) por cada
       columna, o crosstab() de la extensión tablefunc.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 84
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


