/* ========================================================================
   Ejercicio 64 · Nivel Experto · Procedimiento con parámetro opcional
   ========================================================================

   Enunciado:
     Crea dbo.usp_VentasPorSucursal @Anio INT, @SucursalID INT = NULL. Si no
     se pasa la sucursal, debe devolver todas. Ejecútalo para 2024 sin
     sucursal y luego solo para la sucursal 8.

   Conceptos: CREATE PROCEDURE · parámetros por defecto

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 64
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


