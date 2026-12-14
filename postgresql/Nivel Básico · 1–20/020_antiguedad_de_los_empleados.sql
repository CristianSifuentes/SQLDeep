/* ========================================================================
   Ejercicio 20 · Nivel Básico · Antigüedad de los empleados
   ========================================================================

   Enunciado:
     Muestra los empleados que ingresaron antes de 2021 y cuántos años de
     antigüedad tenían al 31/12/2024. El más antiguo primero.

   Conceptos: DATEDIFF

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - DATEDIFF(YEAR, a, b) → EXTRACT(YEAR FROM b) - EXTRACT(YEAR FROM a), o
       EXTRACT(YEAR FROM age(b, a)) para años cumplidos.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 20
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


