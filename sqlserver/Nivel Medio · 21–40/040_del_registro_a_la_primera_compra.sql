  /* ========================================================================
   Ejercicio 40 · Nivel Medio · Del registro a la primera compra
   ========================================================================

   Enunciado:
     Para cada cliente con pedidos, calcula cuántos días pasaron entre su
     fecha de registro y su primer pedido. Muestra los 10 más rápidos. ¿Qué
     tiene de raro el resultado?

   Conceptos: MIN · DATEDIFF · GROUP BY

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 40
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

select top(10)
clientes.ClienteID, 
clientes.Nombre,  
clientes.FechaRegistro, 
min(pedidos.FechaPedido) as FechaPrimerPedido,
DATEDIFF(day, clientes.FechaRegistro, min(pedidos.FechaPedido)) AS dias
from Clientes clientes
inner join Pedidos pedidos
on pedidos.ClienteID = clientes.ClienteID
GROUP BY clientes.ClienteID, clientes.Nombre, clientes.FechaRegistro
ORDER BY dias, clientes.ClienteID, clientes.Nombre, clientes.FechaRegistro;

-- no raro es que hay registros negativos?
-- El primer pedido es anterior a la fecha de registro.
-- tomas compro 406 dias antes de crear su cuenta, lo cual es imposible