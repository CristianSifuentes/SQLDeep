/* ========================================================================
   Ejercicio 20 · Nivel Básico · Antigüedad de los empleados
   ========================================================================

   Enunciado:
     Muestra los empleados que ingresaron antes de 2021 y cuántos años de
     antigüedad tenían al 31/12/2024. El más antiguo primero.

   Conceptos: DATEDIFF

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 20
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
select  emp.Nombre, emp.Apellido, emp.FechaIngreso, '2024-12-31' ,  DATEDIFF(YEAR, emp.FechaIngreso, '2024-12-31') from Empleados emp 
   where emp.FechaIngreso <= '2020-12-31' ORDER BY FechaIngreso;

-- select * from Empleados emp2
-- where DATEDIFF(yy, emp2.FechaIngreso, GETDATE()) > 2
