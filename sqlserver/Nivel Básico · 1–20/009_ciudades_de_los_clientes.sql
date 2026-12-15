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

-- ========================================================================
-- TU INTENTO (comentado para que no se ejecute; queda como historial)
-- ========================================================================
/*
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
*/

-- ========================================================================
-- CORRECCIÓN
-- ========================================================================
-- Qué estaba mal:
--   1. Las consultas de Paises y de PaisID no responden el enunciado.
--   2. "SELECT DISTINCT PaisID ... ORDER BY Nombre" da el error 145: con
--      DISTINCT solo puedes ordenar por columnas que están en el SELECT.
--   3. Agregar Nombre al SELECT quita el error, pero cambia el significado:
--      DISTINCT se aplica a TODA la fila (combinaciones país + nombre).
-- La ciudad es una columna de texto de Clientes (no hay tabla de ciudades).

SELECT DISTINCT c.Ciudad
FROM Clientes c
ORDER BY c.Ciudad;
-- Resultado: 42 ciudades -> Antofagasta, Arequipa, Asunción, …
