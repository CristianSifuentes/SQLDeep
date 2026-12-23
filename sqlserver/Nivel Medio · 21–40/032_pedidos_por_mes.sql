/* ========================================================================
   Ejercicio 32 · Nivel Medio · Pedidos por mes
   ========================================================================

   Enunciado:
     Muestra cuántos pedidos y cuánto se vendió en cada mes de 2024 (año, mes,
     pedidos, total).

   Conceptos: YEAR · MONTH · GROUP BY

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 32
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:




SELECT 
YEAR(pedidos.FechaPedido) as anio,
MONTH(pedidos.FechaPedido) as mes,
COUNT(*) as total,
SUM(pedidos.Total)
FROM pedidos pedidos
WHERE FechaPedido >= '2024-01-01'
  AND FechaPedido <  '2025-01-01'
GROUP BY YEAR(pedidos.FechaPedido), MONTH(FechaPedido)
ORDER BY anio, mes




