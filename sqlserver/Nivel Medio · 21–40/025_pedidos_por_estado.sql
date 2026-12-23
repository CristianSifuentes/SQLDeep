/* ========================================================================
   Ejercicio 25 · Nivel Medio · Pedidos por estado
   ========================================================================

   Enunciado:
     Cuenta cuántos pedidos hay en cada estado, de mayor a menor.

   Conceptos: GROUP BY · COUNT

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 25
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


-- select * from DetallePedidos detalle
-- INNER JOIN Pedidos ped on ped.PedidoID;
select COUNT(*) as total, ped.Estado from Pedidos ped 
GROUP BY ped.Estado
ORDER BY total desc;
