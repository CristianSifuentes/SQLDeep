/* ========================================================================
   Ejercicio 58 · Nivel Avanzado · Varios agrupamientos en uno
   ========================================================================

   Enunciado:
     En una sola consulta obtén: ventas por año, ventas por categoría y el
     total general (sin las combinaciones año×categoría). Agrega una columna
     que indique el nivel.

   Conceptos: GROUPING SETS · GROUPING_ID

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).
     - GROUPING_ID(a, b) → GROUPING(a, b) (en PostgreSQL acepta varias
       columnas y devuelve el mismo número).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 58
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


