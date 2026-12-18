/* ========================================================================
   Ejercicio 28 · Nivel Medio · Clientes frecuentes
   ========================================================================

   Enunciado:
     Lista los clientes con más de 4 pedidos (de cualquier estado), con su
     nombre y número de pedidos.

   Conceptos: HAVING

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 28
   ======================================================================== */
USE Musa;
GO

select cts.ClienteID, ped.Total from Clientes cts 
INNER JOIN Pedidos ped 
on ped.ClienteID = cts.ClienteID
GROUP BY cts.ClienteID, ped.Total;
-- Escribe tu solución aquí:

-- SELECT id_empleado, SUM(ventas_mensuales) AS total_ventas
-- FROM ventas
-- GROUP BY id_empleado
-- HAVING SUM(ventas_mensuales) > 10000;


