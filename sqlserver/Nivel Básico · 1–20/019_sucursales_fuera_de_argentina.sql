/* ========================================================================
   Ejercicio 19 · Nivel Básico · Sucursales fuera de Argentina
   ========================================================================

   Enunciado:
     Lista las sucursales que NO están en Argentina (PaisID 1).

   Conceptos: <> · NOT

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 19
   ======================================================================== */
USE Musa;
GO


select * from Sucursales sc 
where sc.PaisID <> 1;

-- Escribe tu solución aquí:


