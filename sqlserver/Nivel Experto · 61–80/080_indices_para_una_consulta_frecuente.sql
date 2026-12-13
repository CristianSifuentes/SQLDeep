/* ========================================================================
   Ejercicio 80 · Nivel Experto · Índices para una consulta frecuente
   ========================================================================

   Enunciado:
     La consulta más frecuente del sistema es 'pedidos de un cliente en un
     rango de fechas'. Crea un índice no agrupado que la cubra por completo.
     Crea también un índice filtrado para los pedidos 'En proceso'. Ejecuta la
     consulta con SET STATISTICS IO ON y lista los índices de Pedidos.

   Conceptos: Índice compuesto · INCLUDE · índice filtrado

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 80
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


