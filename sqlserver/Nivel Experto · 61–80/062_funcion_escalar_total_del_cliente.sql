/* ========================================================================
   Ejercicio 62 · Nivel Experto · Función escalar: total del cliente
   ========================================================================

   Enunciado:
     Crea la función dbo.fn_TotalCliente(@ClienteID) que devuelva el total
     gastado por el cliente (sin cancelados; 0 si no tiene pedidos). Úsala
     para listar los 5 clientes que más gastaron.

   Conceptos: CREATE FUNCTION escalar

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 62
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


