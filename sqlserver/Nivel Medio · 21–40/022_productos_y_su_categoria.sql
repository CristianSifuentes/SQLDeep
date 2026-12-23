/* ========================================================================
   Ejercicio 22 · Nivel Medio · Productos y su categoría
   ========================================================================

   Enunciado:
     Lista cada producto con el nombre de su categoría, ordenados por
     categoría y luego por precio descendente.

   Conceptos: JOIN

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 22
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


select 
prd.ProductoID,
prd.NombreProducto,
cat.NombreCategoria,
prd.Precio
from Productos prd 
join Categorias cat on cat.CategoriaID = prd.CategoriaID
order by cat.CategoriaID, prd.Precio desc;
