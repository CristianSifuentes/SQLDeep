/* ========================================================================
   Ejercicio 97 · Nivel Muy avanzado · Reescribir consultas no sargables
   ========================================================================

   Enunciado:
     Reescribe estas consultas para que puedan usar índices y comprueba que
     devuelven lo mismo: (a) WHERE YEAR(FechaPedido) = 2024 AND
     MONTH(FechaPedido) = 3; (b) WHERE LEFT(Apellido, 1) = 'G'; (c) WHERE
     CAST(Total AS INT) >= 1000. Crea un índice sobre FechaPedido para la (a).

   Conceptos: Sargabilidad · índices

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 97
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
-- Sargabilidad · índices

