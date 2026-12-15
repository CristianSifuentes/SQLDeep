/* ========================================================================
   Ejercicio 14 · Nivel Básico · Estadísticas de precios
   ========================================================================

   Enunciado:
     Muestra el precio mínimo, máximo y promedio de los productos. Redondea el
     promedio a 2 decimales.

   Conceptos: MIN · MAX · AVG · CAST

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 14
   ======================================================================== */
USE Musa;
GO
select 
pts.ProductoID,
pts.NombreProducto, 
 MAX(round(pts.Precio, 2)) from Productos pts
GROUP BY pts.ProductoID, pts.NombreProducto 
order by pts.ProductoID desc; 
-- Escribe tu solución aquí:

select * from Pedidos ped;
select * from Productos pds;
select 
max(pds.Precio) as max, 
MIN(pds.Precio) as min from productos pds;

