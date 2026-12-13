/* ========================================================================
   Ejercicio 80 · Nivel Experto · Índices para una consulta frecuente
   ========================================================================

   Enunciado:
     La consulta más frecuente del sistema es 'pedidos de un cliente en un
     rango de fechas'. Crea un índice no agrupado que la cubra por completo.
     Crea también un índice filtrado para los pedidos 'En proceso'. Ejecuta la
     consulta con SET STATISTICS IO ON y lista los índices de Pedidos.

   Conceptos: Índice compuesto · INCLUDE · índice filtrado

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - En PostgreSQL todos los índices son "no agrupados": CREATE INDEX nombre
       ON tabla (cols) INCLUDE (…); el índice filtrado se llama índice
       parcial: CREATE INDEX … WHERE estado = 'En proceso';
     - SET STATISTICS IO ON → EXPLAIN (ANALYZE, BUFFERS) SELECT …;
     - sys.indexes → SELECT indexname, indexdef FROM pg_indexes WHERE
       tablename = 'pedidos';

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 80
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


