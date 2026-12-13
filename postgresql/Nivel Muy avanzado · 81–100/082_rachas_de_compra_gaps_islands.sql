/* ========================================================================
   Ejercicio 82 · Nivel Muy avanzado · Rachas de compra (gaps & islands)
   ========================================================================

   Enunciado:
     Para cada cliente, encuentra sus rachas de meses CONSECUTIVOS con al
     menos una compra (sin cancelados). Muestra las rachas de 2 o más meses,
     de la más larga a la más corta.

   Conceptos: Gaps & islands · ROW_NUMBER

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - DATEDIFF(MONTH/QUARTER) no existe: calcula (año*12 + mes) o (año*4 +
       trimestre) con EXTRACT y resta.
     - DATEFROMPARTS(a, m, d) → make_date(a, m, d); el primer día del mes →
       date_trunc('month', fecha).
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 82
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


