/* ========================================================================
   Ejercicio 81 · Nivel Muy avanzado · Calendario con CTE recursiva
   ========================================================================

   Enunciado:
     Sin tablas auxiliares, genera con una CTE recursiva todos los días de
     diciembre de 2024 y muestra para cada día: día de la semana en español,
     pedidos y ventas (sin cancelados), incluidos los días sin ventas.

   Conceptos: CTE recursiva · MAXRECURSION

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 81
   ======================================================================== */
USE Musa;
GO
-- https://www.datacamp.com/tutorial/cte-sql

-- Escribe tu solución aquí:
-- Una CTE (Common Table Expression, o expresión comun de tabla) en SQL es un
-- conjunto de resultados temporal y con nombre que se define mediante la palabra clave 
-- WITH y existe solo durante la ejecucion de una unica instruccion
-- SELECT, INSERT, UPDATE, DELETE O MERGE
-- Es una buena idea cuando necesitas ordenar consultas complejas, reutilizar un bloque de 
-- logica o trabajar con datos jerarquicos
-- una CTE Recursiva es una consulta temporal con nombre en SQL que se hace referencia a si misma
-- para recorrer datos repeditamente o trabajar con estructuras jerarquicas de profundidad variable

-- se divide en dos partes unidas normal mente por UNION ALL:

-- no recursivas 

 --step1 write de base query
--  select ClienteID, Nombre, Apellido from Clientes where PaisID = 1;
-- --step 2 Wrap the query using the WITH keyword to create a CTE
-- with CtsFromPais1 as (
--  select ClienteID, Nombre, Apellido from Clientes where PaisID = 1
-- )
-- step 3 use the cte in the main query 
with CtsFromPais1 as (
 select ClienteID, Nombre, Apellido from Clientes where PaisID = 1
)
select ClienteID, Nombre, Apellido from Clientes where PaisID = 1;





-------------------------------

----
-- miembro ancla
-- miembro recursivo 

--select * from Clientes

-- with RECURSIVE Pedidos as (
--   select 1 as N 
--   union all 
--   select n + 1
--   from Pedidos
--   where n < 5
-- )
-- select n from Pedidos;

