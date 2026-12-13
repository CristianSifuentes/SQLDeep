/* ========================================================================
   Ejercicio 77 · Nivel Experto · Recalcular totales
   ========================================================================

   Enunciado:
     1) Escribe una consulta que detecte los pedidos cuyo Total no coincide
     con la suma de su detalle. 2) Simula un error sumando 100 al total del
     pedido 5 y vuelve a detectar. 3) Corrige todos los totales con un UPDATE
     con JOIN y muestra cuántas filas se corrigieron.

   Conceptos: UPDATE … FROM · @@ROWCOUNT · validación

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 77
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


