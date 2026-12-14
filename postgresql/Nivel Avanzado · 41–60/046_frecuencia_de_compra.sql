/* ========================================================================
   Ejercicio 46 · Nivel Avanzado · Frecuencia de compra
   ========================================================================

   Enunciado:
     Para los clientes con 2 o más pedidos, calcula el promedio de días entre
     un pedido y el siguiente. Muestra los 10 que compran con más frecuencia.

   Conceptos: LEAD · PARTITION BY

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - DATEDIFF(DAY, a, b) → b::date - a::date (restar fechas da días).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 46
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


