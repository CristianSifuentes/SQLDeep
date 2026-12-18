/* ========================================================================
   Ejercicio 24 · Nivel Medio · Compras fuera de una sucursal
   ========================================================================

   Enunciado:
     Dime las compras que NO se hicieron en la 'Sucursal Palermo'. Muestra
     cuántas son y el total vendido. Filtra por el nombre de la sucursal, no
     por su ID.

   Conceptos: JOIN · <> · agregados

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 24
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
select count(*) as Cuantas, SUM(ped.Total) as Suma, suc.NombreSucursal from Pedidos ped
INNER join Sucursales suc on suc.SucursalID <= ped.SucursalID
where suc.NombreSucursal not like '%Palermo%'
GROUP by suc.NombreSucursal
ORDER BY suc.NombreSucursal desc;


