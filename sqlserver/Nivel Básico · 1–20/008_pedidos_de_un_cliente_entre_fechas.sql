/* ========================================================================
   Ejercicio 8 · Nivel Básico · Pedidos de un cliente entre fechas
   ========================================================================

   Enunciado:
     Selecciona los pedidos del cliente Antonio García (ClienteID 81)
     realizados entre el 1 de enero y el 30 de septiembre de 2024, ambos días
     incluidos.

   Conceptos: Filtro combinado · fechas con hora

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 8
   ======================================================================== */
USE Musa;
GO
--  select p.EmpleadoID, p.Estado, p.Estado, p.FechaPedido
--  from Pedidos p 
--  where p.ClienteID = 81
--  and (
--      p.FechaPedido >= '2024-01-01' 
--     and p.FechaPedido < '2024-30-11'
--  )
-- -- Escribe tu solución aquí:

-- entre el 1 de enero y el 30 de septiembre de 2024

select p.ClienteID,p.FechaPedido,p.Estado from Pedidos P
where (p.FechaPedido >= '2024-01-01'
and p.FechaPedido <'2024-11-30') and p.ClienteID = 81
order by p.FechaPedido desc

