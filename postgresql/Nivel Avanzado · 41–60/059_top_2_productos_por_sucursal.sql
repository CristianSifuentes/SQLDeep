/* ========================================================================
   Ejercicio 59 · Nivel Avanzado · Top 2 productos por sucursal
   ========================================================================

   Enunciado:
     Para cada sucursal, muestra sus 2 productos más vendidos en unidades (sin
     cancelados). Usa CROSS APPLY.

   Conceptos: CROSS APPLY · TOP por grupo

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - CROSS APPLY → CROSS JOIN LATERAL (subconsulta) AS alias.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 59
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


