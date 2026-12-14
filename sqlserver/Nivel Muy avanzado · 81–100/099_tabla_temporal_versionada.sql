/* ========================================================================
   Ejercicio 99 · Nivel Muy avanzado · Tabla temporal versionada
   ========================================================================

   Enunciado:
     Crea dbo.ListaPrecios (ProductoID, Precio) como tabla temporal versionada
     por el sistema (SYSTEM_VERSIONING), cárgala desde Productos, cambia el
     precio del producto 1 dos veces y consulta todo su historial con FOR
     SYSTEM_TIME ALL.

   Conceptos: Temporal tables · FOR SYSTEM_TIME

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 99
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
-- Temporal tables · FOR SYSTEM_TIME

