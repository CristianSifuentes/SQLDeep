/* ========================================================================
   Ejercicio 63 · Nivel Experto · Función de tabla: pedidos entre fechas
   ========================================================================

   Enunciado:
     Crea la función con valor de tabla dbo.fn_PedidosCliente(@ClienteID,
     @Desde, @Hasta) que devuelva los pedidos del cliente entre esas fechas,
     ambas incluidas. Pruébala con el cliente 81 en 2024 y luego úsala con
     CROSS APPLY para ver los pedidos de diciembre 2024 de todos los clientes
     Corporativos.

   Conceptos: Inline TVF · CROSS APPLY

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - CROSS APPLY → CROSS JOIN LATERAL (subconsulta) AS alias.
     - CREATE OR ALTER FUNCTION → CREATE OR REPLACE FUNCTION nombre(param
       tipo) RETURNS tipo LANGUAGE sql AS $$ … $$; (o LANGUAGE plpgsql). Los
       parámetros van sin @.
     - Función de tabla: RETURNS TABLE (col1 tipo, col2 tipo) LANGUAGE sql AS
       $$ SELECT … $$; y se usa igual: SELECT * FROM fn(…).
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 63
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


