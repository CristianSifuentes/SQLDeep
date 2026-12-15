/* ========================================================================
   Ejercicio 17 · Nivel Básico · Pedidos de diciembre 2024
   ========================================================================

   Enunciado:
     Lista los pedidos de diciembre de 2024 ordenados por fecha.

   Conceptos: Rangos de fechas

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 17
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


select * from Pedidos P 
where p.FechaPedido >= '2024-12-01' and p.FechaPedido <= '2024-12-31'
order by p.FechaPedido desc;