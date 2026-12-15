/* ========================================================================
   Ejercicio 12 · Nivel Básico · Pedidos sin notas
   ========================================================================

   Enunciado:
     ¿Cuántos pedidos no tienen notas? ¿Y cuántos sí?

   Conceptos: IS NULL · COUNT(columna)

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 12
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
select count(*)  from Pedidos pd 
where pd.Notas is null;

select count(*) from Pedidos pdf 
where pdf.Notas is not null;

