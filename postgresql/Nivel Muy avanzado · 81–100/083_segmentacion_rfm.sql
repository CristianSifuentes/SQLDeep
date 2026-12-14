/* ========================================================================
   Ejercicio 83 · Nivel Muy avanzado · Segmentación RFM
   ========================================================================

   Enunciado:
     Con fecha de corte 2025-01-01, calcula para cada cliente con compras (sin
     cancelados) Recencia (días desde su último pedido), Frecuencia (pedidos)
     y Monetario (gasto). Asigna a cada métrica una puntuación de 1 a 5 con
     NTILE (5 = mejor) y clasifica: 'Campeón' (R, F y M ≥ 4), 'En riesgo' (R ≤
     2 y F ≥ 4), 'Perdido' (R ≤ 2 y F ≤ 2), 'Nuevo' (R ≥ 4 y F ≤ 2) y
     'Regular' el resto. Muestra cuántos clientes y cuánto gasto hay por
     segmento.

   Conceptos: RFM · NTILE · #temporal

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - DATEDIFF(DAY, a, b) → b::date - a::date (restar fechas da días).
     - #tabla temporal → CREATE TEMP TABLE nombre (…) o CREATE TEMP TABLE
       nombre AS SELECT …; DROP TABLE IF EXISTS funciona igual.
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 83
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


