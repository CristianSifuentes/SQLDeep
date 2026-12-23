/* ========================================================================
   Ejercicio 28 · Nivel Medio · Clientes frecuentes
   ========================================================================

   Enunciado:
     Lista los clientes con más de 4 pedidos (de cualquier estado), con su
     nombre y número de pedidos.

   Conceptos: HAVING

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 28
   ======================================================================== */
USE Musa;
GO

select cts.ClienteID, ped.Total from Clientes cts 
INNER JOIN Pedidos ped 
on ped.ClienteID = cts.ClienteID
GROUP BY cts.ClienteID, ped.Total;


-- SELECT id_empleado, SUM(ventas_mensuales) AS total_ventas
-- FROM ventas
-- GROUP BY id_empleado
-- HAVING SUM(ventas_mensuales) > 10000;



-- Escribe tu solución aquí:

-- select 
-- suc.PaisID, pais.NombrePais, SUM(ped.Total) as TotalPorSucursal
-- from Pedidos ped INNER JOIN Sucursales suc on suc.SucursalID = ped.SucursalID
-- INNER join Paises pais on pais.PaisID = suc.PaisID
-- where ped.Estado != 'Cancelados'
-- GROUP BY suc.PaisID, pais.NombrePais
-- ORDER BY suc.PaisID, pais.NombrePais;

