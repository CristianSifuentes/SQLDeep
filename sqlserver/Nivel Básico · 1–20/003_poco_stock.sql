/* ========================================================================
   Ejercicio 3 · Nivel Básico · Poco stock
   ========================================================================

   Enunciado:
     Muestra los 5 productos con menos stock (nombre y stock).

   Conceptos: TOP · ORDER BY

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 3
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
select top(5) p.NombreProducto, p.Precio, p.Stock 
from Productos p 
order by p.Stock asc;

