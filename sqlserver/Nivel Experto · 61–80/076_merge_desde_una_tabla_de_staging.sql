/* ========================================================================
   Ejercicio 76 · Nivel Experto · MERGE desde una tabla de staging
   ========================================================================

   Enunciado:
     Crea #Staging con 3 productos: PINT-002 (precio 359.99, stock 50), y dos
     nuevos: LIB-005 'Guayasamín - Obra Esencial' (cat. 6, 19.99, 120) y
     ILUS-005 'Lámina Colibríes de Colombia' (cat. 8, 29.99, 80). Con MERGE,
     actualiza precio y stock de los que ya existen e inserta los nuevos.
     Muestra qué acción se hizo en cada uno.

   Conceptos: MERGE · $action

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 76
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


