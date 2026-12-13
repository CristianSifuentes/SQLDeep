/* ========================================================================
   Ejercicio 47 · Nivel Avanzado · Promedio móvil de 3 meses
   ========================================================================

   Enunciado:
     Calcula las ventas mensuales de 2023 y 2024 (sin cancelados) y su
     promedio móvil de 3 meses (el mes actual y los 2 anteriores).

   Conceptos: AVG() OVER · ROWS BETWEEN

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - DATEFROMPARTS(a, m, d) → make_date(a, m, d); el primer día del mes →
       date_trunc('month', fecha).
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 47
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


