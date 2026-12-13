/* ========================================================================
   Ejercicio 62 · Nivel Experto · Función escalar: total del cliente
   ========================================================================

   Enunciado:
     Crea la función dbo.fn_TotalCliente(@ClienteID) que devuelva el total
     gastado por el cliente (sin cancelados; 0 si no tiene pedidos). Úsala
     para listar los 5 clientes que más gastaron.

   Conceptos: CREATE FUNCTION escalar

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - ISNULL(a, b) → COALESCE(a, b).
     - CREATE OR ALTER FUNCTION → CREATE OR REPLACE FUNCTION nombre(param
       tipo) RETURNS tipo LANGUAGE sql AS $$ … $$; (o LANGUAGE plpgsql). Los
       parámetros van sin @.
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 62
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


