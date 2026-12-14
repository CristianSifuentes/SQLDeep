/* ========================================================================
   Ejercicio 66 · Nivel Experto · Tabla temporal para segmentar
   ========================================================================

   Enunciado:
     Guarda en la tabla temporal #Gasto2024 el número de pedidos y el gasto de
     cada cliente en 2024 (sin cancelados). Créale un índice y luego segmenta
     a los clientes: 'Alto' (≥ 3000), 'Medio' (≥ 1000) y 'Bajo'.

   Conceptos: #tabla temporal · SELECT INTO

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - #tabla temporal → CREATE TEMP TABLE nombre (…) o CREATE TEMP TABLE
       nombre AS SELECT …; DROP TABLE IF EXISTS funciona igual.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 66
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


