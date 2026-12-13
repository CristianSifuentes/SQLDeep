/* ========================================================================
   Ejercicio 72 · Nivel Experto · Procedimiento transaccional robusto
   ========================================================================

   Enunciado:
     Crea dbo.usp_CrearPedido (@ClienteID, @SucursalID, @EmpleadoID,
     @ProductoID, @Cantidad, @PedidoID OUTPUT). Debe descontar stock solo si
     alcanza y lanzar el error 50001 con THROW si no alcanza. Usa XACT_ABORT,
     TRY…CATCH y ROLLBACK. Pruébalo con una compra válida (producto 21, 1
     unidad) y una inválida (producto 14, 999 unidades).

   Conceptos: THROW · XACT_ABORT · patrón de transacción

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 72
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


