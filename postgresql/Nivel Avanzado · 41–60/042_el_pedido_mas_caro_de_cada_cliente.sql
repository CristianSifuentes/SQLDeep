/* ========================================================================
   Ejercicio 42 · Nivel Avanzado · El pedido más caro de cada cliente
   ========================================================================

   Enunciado:
     Para cada cliente, muestra solo su pedido de mayor total (uno por
     cliente). Muestra los 10 clientes con el pedido máximo más alto.

   Conceptos: ROW_NUMBER · PARTITION BY

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 42
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


