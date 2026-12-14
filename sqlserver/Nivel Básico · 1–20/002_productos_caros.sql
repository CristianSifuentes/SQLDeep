/* ========================================================================
   Ejercicio 2 · Nivel Básico · Productos caros
   ========================================================================

   Enunciado:
     Muestra código, nombre y precio de los productos que cuestan más de 500,
     del más caro al más barato.

   Conceptos: WHERE · ORDER BY DESC

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 2
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

select p.ProductoID, p.CodigoProducto, p.NombreProducto, p.Precio from Productos p
where p.Precio > 500
order by  p.Precio desc;
