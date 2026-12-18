/* ========================================================================
   Ejercicio 18 · Nivel Básico · Pedidos grandes completados
   ========================================================================

   Enunciado:
     Muestra los pedidos completados con un total mayor a 2000.

   Conceptos: AND

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 18
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


select p.PedidoID, p.Total from Pedidos p where p.Estado = 'Completado'
and p.Total > 2000
order by p.FechaPedido desc;