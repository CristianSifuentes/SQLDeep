/* ========================================================================
   Ejercicio 29 · Nivel Medio · Clientes sin pedidos
   ========================================================================

   Enunciado:
     ¿Qué clientes nunca han hecho un pedido? Resuélvelo con LEFT JOIN.

   Conceptos: LEFT JOIN · IS NULL (anti-join)

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 29
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

select * from Clientes clientes
LEFT JOIN Pedidos pedido
on pedido.ClienteID = clientes.ClienteID and pedido.ClienteID is NULL;

select * from Clientes clientes
LEFT JOIN Pedidos pedido
on pedido.ClienteID = clientes.ClienteID and pedido.ClienteID is not NULL;
