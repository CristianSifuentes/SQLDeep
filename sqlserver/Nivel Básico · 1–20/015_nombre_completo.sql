/* ========================================================================
   Ejercicio 15 · Nivel Básico · Nombre completo
   ========================================================================

   Enunciado:
     Muestra el ID y el nombre completo de los clientes ('Nombre Apellido') en
     una sola columna llamada NombreCompleto, junto con su email.

   Conceptos: CONCAT · alias

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 15
   ======================================================================== */
USE Musa;
GO

select cts.ClienteID,  CONCAT(cts.Nombre,' ' ,cts.Apellido) as NombreCompleto, cts.Email from Clientes cts
order by cts.ClienteID desc;

-- Escribe tu solución aquí:


