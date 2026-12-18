/* ========================================================================
   Ejercicio 10 · Nivel Básico · Vendedores
   ========================================================================

   Enunciado:
     Lista nombre, apellido y cargo de los empleados cuyo cargo es 'Vendedor
     Senior' o 'Vendedor Junior'.

   Conceptos: IN

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 10
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
select * from  Empleados;
select e.Nombre, e.Apellido, e.Cargo from Empleados e
where e.Cargo = 'Vendedor Senior' or e.Cargo = 'Vendedor Junior'
ORDER BY e.FechaIngreso desc
;


