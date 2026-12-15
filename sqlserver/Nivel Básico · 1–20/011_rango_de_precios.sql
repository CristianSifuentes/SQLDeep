/* ========================================================================
   Ejercicio 11 · Nivel Básico · Rango de precios
   ========================================================================

   Enunciado:
     Muestra los productos con precio entre 50 y 150 (incluidos), ordenados
     por precio.

   Conceptos: BETWEEN

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 11
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

select pd.ProductoID, pd.CodigoProducto, pd.NombreProducto, pd.Precio from Productos pd 
where pd.Precio >= 50 and pd.Precio <= 150
order by pd.Precio;
