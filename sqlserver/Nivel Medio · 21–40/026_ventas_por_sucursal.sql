/* ========================================================================
   Ejercicio 26 · Nivel Medio · Ventas por sucursal
   ========================================================================

   Enunciado:
     Calcula el total vendido por sucursal (solo pedidos 'Completado'),
     mostrando el nombre de la sucursal, de mayor a menor.

   Conceptos: JOIN + GROUP BY

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 26
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

    --  Calcula el total vendido por sucursal (solo pedidos 'Completado'),
    --  mostrando el nombre de la sucursal, de mayor a menor.

-- select count(*) as Cuantas, SUM(ped.Total) as Suma, suc.NombreSucursal from Pedidos ped
-- INNER join Sucursales suc on suc.SucursalID = ped.SucursalID
-- where suc.NombreSucursal not like '%Palermo%'
-- GROUP by suc.NombreSucursal
-- ORDER BY suc.NombreSucursal desc;




select 
SUM(ped.Total) as TotalPorSucursal, ped.SucursalID, suc.NombreSucursal
from Pedidos ped INNER JOIN Sucursales suc 
on suc.SucursalID = ped.SucursalID
where ped.Estado = 'Completado'
GROUP BY ped.SucursalID, suc.NombreSucursal
ORDER BY ped.SucursalID, suc.NombreSucursal;

-- select * ped.SucursalID from Pedidos ped
-- GROUP BY ped.SucursalID 
-- order by ped.SucursalID;
-- select * from DetallePedidos;
-- select * from Pedidos;
-- select * from Sucursales;
