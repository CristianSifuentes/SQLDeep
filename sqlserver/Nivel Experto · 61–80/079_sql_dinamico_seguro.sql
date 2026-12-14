/* ========================================================================
   Ejercicio 79 · Nivel Experto · SQL dinámico seguro
   ========================================================================

   Enunciado:
     Construye una búsqueda de pedidos con filtros opcionales @Estado,
     @SucursalID y @Desde. Solo deben aparecer en el WHERE los filtros que no
     sean NULL. Ejecútala con sp_executesql y parámetros (no concatenes
     valores). Prueba con @Estado = 'Enviado' y @Desde = '2024-10-01'.

   Conceptos: sp_executesql · prevención de SQL injection

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 79
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


