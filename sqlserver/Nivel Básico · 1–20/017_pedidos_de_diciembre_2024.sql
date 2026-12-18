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

-- ========================================================================
-- TU INTENTO (comentado para que no se ejecute; queda como historial)
-- ========================================================================
/*
-- Escribe tu solución aquí:


select * from Pedidos P 
where p.FechaPedido >= '2024-12-01' and p.FechaPedido <= '2025-01-01'
order by p.FechaPedido desc;
*/

-- ========================================================================
-- CORRECCIÓN
-- ========================================================================
-- Qué estaba mal:
--   1. "<= '2024-12-31'" corta a las 00:00 del 31 y perdía el pedido del 31
--      a las 10:07 (salían 9 en vez de 10).
--   2. "<= '2025-01-01'" da 10, pero incluiría un pedido hecho justo el
--      01/01/2025 a las 00:00, que no es de diciembre.
--   3. "Ordenados por fecha" se entiende de la más antigua a la más reciente.
-- Patrón:  >= primer día del mes   AND   < primer día del mes siguiente.

SELECT *
FROM Pedidos p
WHERE p.FechaPedido >= '2024-12-01'
  AND p.FechaPedido <  '2025-01-01'
ORDER BY p.FechaPedido;
-- Resultado: 10 pedidos
