/* ========================================================================
   Ejercicio 21 · Nivel Medio · Pedidos con nombres
   ========================================================================

   Enunciado:
     Muestra los 10 pedidos más recientes con: PedidoID, fecha, nombre
     completo del cliente, nombre de la sucursal y total.

   Conceptos: INNER JOIN de 3 tablas

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 21
   ======================================================================== */
USE Musa;
GO

select top 10
p.PedidoID, 
p.FechaPedido, 
CONCAT(cts.Nombre, ' ', cts.Apellido) AS NombreCompleto, 
suc.NombreSucursal,
p.Total
from Pedidos p
INNER JOIN Clientes cts on cts.ClienteID = p.ClienteID
INNER JOIN Sucursales suc on suc.SucursalID = p.SucursalID
order by p.FechaPedido desc;

-- Escribe tu solución aquí:
