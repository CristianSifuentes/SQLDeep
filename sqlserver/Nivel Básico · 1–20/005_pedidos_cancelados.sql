/* ========================================================================
   Ejercicio 5 · Nivel Básico · Pedidos cancelados
   ========================================================================

   Enunciado:
     Muestra PedidoID, fecha y total de todos los pedidos con estado
     'Cancelado', del más reciente al más antiguo.

   Conceptos: WHERE con texto

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 5
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

select ped.PedidoID, ped.FechaPedido, ped.Total from Pedidos ped 
where ped.Estado = 'cancelado'
order by ped.FechaPedido desc;

-- porque: La intercalacion (collation) por defecto no distingue mayusculas 
-- 'cancelado' tambien coincidiría
