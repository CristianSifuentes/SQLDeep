/* ========================================================================
   Ejercicio 71 · Nivel Experto · TRY…CATCH
   ========================================================================

   Enunciado:
     Intenta insertar en el pedido 1 una línea del producto 30 con Cantidad =
     0 dentro de una transacción con TRY…CATCH. En el CATCH, deshaz la
     transacción y muestra el número, la línea y el mensaje del error.

   Conceptos: TRY…CATCH · ERROR_*()

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 71
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


