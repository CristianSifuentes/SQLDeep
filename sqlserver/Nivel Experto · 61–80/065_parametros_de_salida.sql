/* ========================================================================
   Ejercicio 65 · Nivel Experto · Parámetros de salida
   ========================================================================

   Enunciado:
     Crea dbo.usp_ResumenCliente @ClienteID, @NumPedidos OUTPUT, @TotalGastado
     OUTPUT, @UltimoPedido OUTPUT. Ejecútalo para el cliente 33 y muestra los
     valores devueltos.

   Conceptos: OUTPUT parameters

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 65
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


