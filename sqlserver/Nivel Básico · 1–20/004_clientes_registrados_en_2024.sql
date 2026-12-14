/* ========================================================================
   Ejercicio 4 · Nivel Básico · Clientes registrados en 2024
   ========================================================================

   Enunciado:
     Lista nombre, apellido y fecha de registro de los clientes que se
     registraron durante 2024. Resuélvelo con un rango de fechas, no con
     YEAR().

   Conceptos: Rangos de fechas · sargabilidad

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 4
   ======================================================================== */
USE Musa;
GO

select 
cts.Nombre, 
cts.Apellido, 
cts.FechaRegistro 
from Clientes cts
where cts.FechaRegistro <= '2025-01-01'
and cts.FechaRegistro >= '2024-01-01'
order by cts.ClienteID;
-- Escribe tu solución aquí:


