/* ========================================================================
   Ejercicio 27 · Nivel Medio · Ventas por país
   ========================================================================

   Enunciado:
     Calcula las ventas por país de la sucursal, sin contar pedidos
     cancelados. Muestra país, número de pedidos y total.

   Conceptos: JOIN encadenado

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 27
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


select 
suc.PaisID, pais.NombrePais, SUM(ped.Total) as TotalPorSucursal
from Pedidos ped INNER JOIN Sucursales suc on suc.SucursalID = ped.SucursalID
INNER join Paises pais on pais.PaisID = suc.PaisID
where ped.Estado != 'Cancelados'
GROUP BY suc.PaisID, pais.NombrePais
ORDER BY suc.PaisID, pais.NombrePais;

select * from Sucursales;

