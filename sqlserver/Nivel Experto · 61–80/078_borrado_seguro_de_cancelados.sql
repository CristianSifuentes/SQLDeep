/* ========================================================================
   Ejercicio 78 · Nivel Experto · Borrado seguro de cancelados
   ========================================================================

   Enunciado:
     Dentro de una transacción, elimina los pedidos cancelados y su detalle
     respetando las FK. Imprime cuántas filas se borraron en cada tabla y
     termina con ROLLBACK (es una práctica: cámbialo a COMMIT solo si estás
     seguro).

   Conceptos: DELETE con JOIN · orden por FK

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 78
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


