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

-- ========================================================================
-- CORRECCIÓN
-- ========================================================================
-- Tus dos consultas están bien (178 sin notas, 22 con notas).
-- Versión en UNA consulta: COUNT(*) cuenta filas; COUNT(columna) ignora los NULL.
SELECT COUNT(*) - COUNT(p.Notas) AS SinNotas,
       COUNT(p.Notas)            AS ConNotas
FROM Pedidos p;
-- Resultado: 178 | 22

-- Reto: los pedidos 196 ('') y 199 ('   ') cuentan como "con notas",
-- pero están vacíos. TRIM quita los espacios y NULLIF('', '') devuelve NULL:
SELECT COUNT(*) - COUNT(NULLIF(TRIM(p.Notas), '')) AS SinNotas,
       COUNT(NULLIF(TRIM(p.Notas), ''))            AS ConNotas
FROM Pedidos p;
-- Resultado: 180 | 20
-- Curiosidad: en SQL Server NULLIF(p.Notas, '') solo ya da 20, porque al
-- comparar textos ignora los espacios finales ('   ' = '' es verdadero).
-- En PostgreSQL no pasa: ahí sí necesitas TRIM.
