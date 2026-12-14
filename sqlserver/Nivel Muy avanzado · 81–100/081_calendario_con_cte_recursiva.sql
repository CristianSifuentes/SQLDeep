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
-- es mejor vista cuando hay tabla recursivas
-- Idea: Árbol de categorías (recomendado)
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
-- todos los empleados que participaron en una compra 
-- en mes pasado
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

with pdos_fechas as (
select cast('2024-12-01' as date) as fecha
   UNION ALL 
select DATEADD(day, 1, FechaPedido) from Pedidos
    where FechaPedido < '2024-12-31' and FechaPedido >= '2024-01-31'
)
select fecha as FechaCTEs from pdos_fechas order by fecha
option (MAXRECURSION 100);



-- todos los dias de diciembre de 2024
-- 1 de diciembre
-- 2 de diciembre
-- 3 de diciembre

-- 31 de diciembre
-- select * from Pedidos
-- where FechaPedido BETWEEN '2024-12-01' 
-- and  '2024-12-01';

-- usar >= es la forma correcta cuando se usan fechas y horas 
-- != cancelado cumple con lo necesario
SELECT *
FROM pedidos
WHERE (FechaPedido >= cast('2024-12-01' as datetime2)
  AND FechaPedido < cast('2024-12-31' as datetime2))
  and Estado != 'Cancelado';

  -- select * from Pedidos where Estado != 'Cancelado'
  -- select * from DetallePedidos
  /*
     Sin tablas auxiliares, genera con una CTE recursiva todos los días de
     diciembre de 2024 y muestra para cada día: día de la semana en español,
     pedidos y ventas (sin cancelados), incluidos los días sin ventas.
  */
  --- se llamara a si misma, 
  --- hay que sacar todos pedidos de diciemnbre que no esten cancelados 

  -- lo que hay que revisar
  -- limite superior, ver si mi rango incluye 31 de diciembre a las 10:00
  -- select * fdevuelve pedidos sueltos, pero el ejercicio pide una 
  -- fila por dia con la cantidad de pedidos
  -- 1 diciembre - 12 -  cantidad de pedidos y el total vendido