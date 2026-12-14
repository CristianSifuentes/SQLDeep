/* ========================================================================
   Ejercicio 74 · Nivel Experto · Auditoría de precios
   ========================================================================

   Enunciado:
     Crea la tabla dbo.AuditoriaPrecios y un trigger AFTER UPDATE en Productos
     que registre ProductoID, precio anterior, precio nuevo, usuario y fecha
     cada vez que cambie un precio. Prueba subiendo 5 % los precios de la
     categoría Materiales de Arte (ID 4).

   Conceptos: Trigger · inserted / deleted

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 74
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


