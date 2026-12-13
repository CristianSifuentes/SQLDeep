/* ========================================================================
   Ejercicio 83 · Nivel Muy avanzado · Segmentación RFM
   ========================================================================

   Enunciado:
     Con fecha de corte 2025-01-01, calcula para cada cliente con compras (sin
     cancelados) Recencia (días desde su último pedido), Frecuencia (pedidos)
     y Monetario (gasto). Asigna a cada métrica una puntuación de 1 a 5 con
     NTILE (5 = mejor) y clasifica: 'Campeón' (R, F y M ≥ 4), 'En riesgo' (R ≤
     2 y F ≥ 4), 'Perdido' (R ≤ 2 y F ≤ 2), 'Nuevo' (R ≥ 4 y F ≤ 2) y
     'Regular' el resto. Muestra cuántos clientes y cuánto gasto hay por
     segmento.

   Conceptos: RFM · NTILE · #temporal

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 83
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


