/* ========================================================================
   Ejercicio 88 · Nivel Muy avanzado · Detección de anomalías
   ========================================================================

   Enunciado:
     Encuentra los pedidos (sin cancelados) cuyo total supera la media de su
     sucursal en más de 2 desviaciones estándar. Muestra el z-score.

   Conceptos: STDEV() OVER · z-score

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - STDEV → STDDEV (o STDDEV_SAMP).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 88
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


