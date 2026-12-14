/* ========================================================================
   Ejercicio 81 · Nivel Muy avanzado · Calendario con CTE recursiva
   ========================================================================

   Enunciado:
     Sin tablas auxiliares, genera con una CTE recursiva todos los días de
     diciembre de 2024 y muestra para cada día: día de la semana en español,
     pedidos y ventas (sin cancelados), incluidos los días sin ventas.

   Conceptos: CTE recursiva · MAXRECURSION

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - ISNULL(a, b) → COALESCE(a, b).
     - CTE recursiva: escribe WITH RECURSIVE (la palabra RECURSIVE es
       obligatoria) y no existe MAXRECURSION. Alternativa:
       generate_series('2024-12-01'::date, '2024-12-31', '1 day').
     - DATENAME(WEEKDAY, x) con SET LANGUAGE Spanish → TO_CHAR(x, 'TMDay') con
       SET lc_time = 'es_ES.UTF-8';

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 81
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


