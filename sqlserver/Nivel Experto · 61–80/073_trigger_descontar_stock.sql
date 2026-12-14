/* ========================================================================
   Ejercicio 73 · Nivel Experto · Trigger: descontar stock
   ========================================================================

   Enunciado:
     Crea un trigger AFTER INSERT sobre DetallePedidos que descuente
     automáticamente el stock de los productos insertados. Debe funcionar
     aunque se inserten varias filas a la vez. Pruébalo insertando 3 unidades
     del producto 21 en un pedido que aún no lo tenga, y muestra el stock
     antes y después. Al final, elimina el trigger.

   Conceptos: CREATE TRIGGER · tabla inserted

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 73
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


