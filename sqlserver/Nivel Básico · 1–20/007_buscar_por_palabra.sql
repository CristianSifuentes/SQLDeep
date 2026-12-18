/* ========================================================================
   Ejercicio 7 · Nivel Básico · Buscar por palabra
   ========================================================================

   Enunciado:
     Muestra las obras y productos cuyo nombre contiene la palabra 'Óleo' en
     cualquier posición.

   Conceptos: LIKE '%texto%'

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 7
   ======================================================================== */
USE Musa;
GO

select 
p.CodigoProducto, 
p.NombreProducto, 
p.Precio
 from 
Productos p where p.NombreProducto like '%Óleo%'
order by CodigoProducto desc;

-- Escribe tu solución aquí:


