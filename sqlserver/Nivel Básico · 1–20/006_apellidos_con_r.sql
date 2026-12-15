/* ========================================================================
   Ejercicio 6 · Nivel Básico · Apellidos con R
   ========================================================================

   Enunciado:
     Lista los clientes cuyo apellido empieza con la letra R, ordenados por
     apellido y nombre.

   Conceptos: LIKE · comodín %

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 6
   ======================================================================== */
USE Musa;
GO

select * from Clientes cts 
where cts.Apellido like 'R%' 
order by cts.Apellido, cts.Nombre;
-- Escribe tu solución aquí:


