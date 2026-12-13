/* ========================================================================
   Ejercicio 40 · Nivel Medio · Del registro a la primera compra
   ========================================================================

   Enunciado:
     Para cada cliente con pedidos, calcula cuántos días pasaron entre su
     fecha de registro y su primer pedido. Muestra los 10 más rápidos. ¿Qué
     tiene de raro el resultado?

   Conceptos: MIN · DATEDIFF · GROUP BY

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - DATEDIFF(DAY, a, b) → b::date - a::date (restar fechas da días).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 40
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


