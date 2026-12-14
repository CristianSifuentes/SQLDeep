/* ========================================================================
   Ejercicio 93 · Nivel Muy avanzado · Comparación interanual
   ========================================================================

   Enunciado:
     Muestra, mes por mes, las ventas de 2023 y 2024 (sin cancelados) lado a
     lado, con la diferencia absoluta y el crecimiento porcentual.

   Conceptos: Agregación condicional · YoY

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 93
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


