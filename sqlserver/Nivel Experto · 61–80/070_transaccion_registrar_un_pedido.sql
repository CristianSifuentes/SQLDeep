/* ========================================================================
   Ejercicio 70 · Nivel Experto · Transacción: registrar un pedido
   ========================================================================

   Enunciado:
     En una transacción, registra un pedido nuevo del cliente 7 en la sucursal
     8, atendido por un empleado de esa sucursal, con estado 'En proceso'.
     Agrega 2 unidades del producto 21 y 3 del 23 al precio actual, descuenta
     el stock y actualiza el total del pedido. Muestra el pedido y su detalle.

   Conceptos: BEGIN TRAN · SCOPE_IDENTITY · COMMIT

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 70
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


