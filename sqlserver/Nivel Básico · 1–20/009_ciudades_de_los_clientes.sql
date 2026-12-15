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

select distinct cts.PaisID, cts.Nombre from Clientes cts 
ORDER BY cts.Nombre;

select distinct(cts2.Ciudad) from Clientes cts2;
-- Escribe tu solución aquí:

-- Fails because 'created_at' is not in the SELECT list
-- SELECT DISTINCT category 
-- FROM products 
-- ORDER BY created_at;


-- SELECT DISTINCT category, created_at 
-- FROM products 
-- ORDER BY created_at;