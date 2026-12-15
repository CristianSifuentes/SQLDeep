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

-- ========================================================================
-- TU INTENTO (comentado para que no se ejecute; queda como historial)
-- ========================================================================
/*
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
*/

-- ========================================================================
-- CORRECCIÓN
-- ========================================================================
-- Qué estaba mal:
--   1. El límite superior era '2024-11-30' (noviembre); el enunciado dice
--      hasta el 30 de SEPTIEMBRE. Por eso se colaba el pedido 39 (28 de octubre).
--   2. Con "<=" una fecha sin hora vale 00:00:00, así que "<= '2024-09-30'"
--      perdería los pedidos del 30 hechos después de medianoche.
-- Patrón:  >= primer día   AND   < día SIGUIENTE al último día.

SELECT p.PedidoID, p.FechaPedido, p.Estado, p.Total
FROM Pedidos p
WHERE p.ClienteID = 81
  AND p.FechaPedido >= '2024-01-01'
  AND p.FechaPedido <  '2024-10-01'     -- día siguiente al 30/09
ORDER BY p.FechaPedido;
-- Resultado: 3 pedidos -> 110 (04/01), 51 (18/08), 197 (23/09)
