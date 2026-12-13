/* ========================================================================
   Ejercicio 87 · Nivel Muy avanzado · Mediana vs promedio
   ========================================================================

   Enunciado:
     Para cada sucursal calcula la mediana y el promedio del total de pedido
     (sin cancelados). ¿En qué sucursales el promedio supera mucho a la
     mediana y qué significa eso?

   Conceptos: PERCENTILE_CONT

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - PERCENTILE_CONT en PostgreSQL es una función de agregado:
       PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY Total) con GROUP BY (sin
       OVER ni DISTINCT).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 87
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


