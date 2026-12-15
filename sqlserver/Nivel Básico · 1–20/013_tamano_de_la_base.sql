/* ========================================================================
   Ejercicio 13 · Nivel Básico · Tamaño de la base
   ========================================================================

   Enunciado:
     En una sola consulta, muestra cuántos clientes, productos y pedidos hay.

   Conceptos: Subconsultas escalares

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 13
   ======================================================================== */
USE Musa;
GO
-- una subconsulta escalar en SQL es una consulta anidada entre parentesis que devuelvem un 
-- unico valor 
-- Escribe tu solución aquí:


-- select * from Clientes cts;
-- select * from Productos prd;
-- select * from Pedidos pds;


select 
COUNT(distinct(cts.ClienteID)) as Clientes, 
COUNT(distinct(ped.PedidoID)) as Pedidos, 
COUNT(distinct(pts.ProductoID)) as Productos
from Clientes cts left JOIN Pedidos ped on ped.ClienteID = cts.ClienteID left JOIN
Productos pts on pts.ProductoID = ped.PedidoID;

select COUNT(*) from Pedidos pds;
select COUNT(*) from Productos pds; 
select COUNT(*) from Clientes cts ;




