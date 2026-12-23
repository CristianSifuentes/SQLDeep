/* ========================================================================
   Ejercicio 30 · Nivel Medio · Productos más vendidos
   ========================================================================

   Enunciado:
     Muestra los 10 productos con más unidades vendidas (suma de Cantidad en
     DetallePedidos).

   Conceptos: SUM · GROUP BY · TOP

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 30
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


select top 10 detallepedidos.PedidoID, SUM(detallepedidos.Cantidad) from DetallePedidos detallepedidos
GROUP BY detallepedidos.PedidoID;
