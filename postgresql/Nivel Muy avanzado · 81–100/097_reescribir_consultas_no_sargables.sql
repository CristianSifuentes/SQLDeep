/* ========================================================================
   Ejercicio 97 · Nivel Muy avanzado · Reescribir consultas no sargables
   ========================================================================

   Enunciado:
     Reescribe estas consultas para que puedan usar índices y comprueba que
     devuelven lo mismo: (a) WHERE YEAR(FechaPedido) = 2024 AND
     MONTH(FechaPedido) = 3; (b) WHERE LEFT(Apellido, 1) = 'G'; (c) WHERE
     CAST(Total AS INT) >= 1000. Crea un índice sobre FechaPedido para la (a).

   Conceptos: Sargabilidad · índices

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - YEAR(x) / MONTH(x) → EXTRACT(YEAR FROM x) / EXTRACT(MONTH FROM x).
     - En PostgreSQL todos los índices son "no agrupados": CREATE INDEX nombre
       ON tabla (cols) INCLUDE (…); el índice filtrado se llama índice
       parcial: CREATE INDEX … WHERE estado = 'En proceso';
     - En PostgreSQL LIKE distingue mayúsculas y minúsculas; usa ILIKE para no
       distinguirlas.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 97
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


