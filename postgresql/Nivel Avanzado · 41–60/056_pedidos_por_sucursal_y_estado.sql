/* ========================================================================
   Ejercicio 56 · Nivel Avanzado · Pedidos por sucursal y estado
   ========================================================================

   Enunciado:
     Muestra una matriz: filas = sucursales, columnas = estados (Completado,
     Enviado, En proceso, Cancelado), valores = número de pedidos.

   Conceptos: PIVOT con COUNT

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - PIVOT no existe: usa SUM(…) FILTER (WHERE col = valor) por cada
       columna, o crosstab() de la extensión tablefunc.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 56
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


