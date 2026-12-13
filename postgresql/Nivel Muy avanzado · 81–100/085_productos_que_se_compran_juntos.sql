/* ========================================================================
   Ejercicio 85 · Nivel Muy avanzado · Productos que se compran juntos
   ========================================================================

   Enunciado:
     Encuentra los 10 pares de productos que más veces aparecen juntos en un
     mismo pedido. Agrega la 'confianza' A→B: de los pedidos que tienen A, qué
     porcentaje también tiene B.

   Conceptos: Self-join · market basket

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 85
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


