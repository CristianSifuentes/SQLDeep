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

-- ========================================================================
-- TU INTENTO (comentado para que no se ejecute; queda como historial)
-- ========================================================================
/*
-- una subconsulta escalar en SQL es una consulta anidada entre parentesis que devuelvem un 
-- unico valor 
-- Escribe tu solución aquí:


-- select * from Clientes cts;
-- select * from Productos prd;
-- select * from Pedidos pds;


select 
COUNT(distinct(cts.ClienteID)) as Clientes, 
COUNT(distinct(ped.PedidoID)) as Pedidos, 
COUNT(distinct(prd.ProductoID)) as Productos
from Clientes cts 
left JOIN Pedidos ped on ped.ClienteID = cts.ClienteID 
LEFT JOIN DetallePedidos dtp on dtp.PedidoID = ped.PedidoID
LEFT JOIN Productos prd on prd.ProductoID = dtp.ProductoID 

select COUNT(*) from Pedidos pds;
select COUNT(*) from Productos pds; 
select COUNT(*) from Clientes cts ;
select * from Pedidos;
select * from DetallePedidos;
*/

-- ========================================================================
-- CORRECCIÓN
-- ========================================================================
-- Qué estaba mal:
--   1. Primer intento: el JOIN ProductoID = PedidoID no tiene sentido.
--   2. Segundo intento (Clientes -> Pedidos -> DetallePedidos -> Productos):
--      cuenta los productos VENDIDOS, no los del catálogo. Da 39 solo porque
--      todos se vendieron alguna vez. Además combina ~600 filas para contar.
-- Las tablas no tienen que relacionarse: cada conteo es independiente.
-- Subconsulta escalar = consulta entre paréntesis que devuelve UN valor.

SELECT (SELECT COUNT(*) FROM Clientes)  AS Clientes,
       (SELECT COUNT(*) FROM Productos) AS Productos,
       (SELECT COUNT(*) FROM Pedidos)   AS Pedidos;
-- Resultado: 100 | 39 | 200
