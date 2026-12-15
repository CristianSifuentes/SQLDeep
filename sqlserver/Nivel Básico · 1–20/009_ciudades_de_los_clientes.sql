/* ========================================================================
   Ejercicio 9 · Nivel Básico · Ciudades de los clientes
   ========================================================================

   Enunciado:
     Obtén la lista de ciudades distintas donde viven los clientes, en orden
     alfabético.

   Conceptos: DISTINCT

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 9
   ======================================================================== */
USE Musa;
GO


select * from Paises

select distinct(cts.PaisID) from Clientes cts 

select distinct(cts2.Ciudad) from Clientes cts2;
-- Escribe tu solución aquí:


