/* ========================================================================
   Ejercicio 84 · Nivel Muy avanzado · Análisis de cohortes
   ========================================================================

   Enunciado:
     Agrupa a los clientes por el trimestre de su primera compra (cohorte) y
     cuenta cuántos de ellos compraron en el trimestre 0, 1, 2… después de esa
     primera compra. Presenta una matriz cohorte × trimestre (T0 a T7).

   Conceptos: Cohortes · DATEDIFF(QUARTER) · PIVOT

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 84
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
-- Analisis de cohortes en SQL . agrupa usuarios o clientes que comparten un evento inicial comun 
-- (como su mes de registro o primera compra) y mide su comportamiento 
-- como retencionm recurrencia o ingresos - a lo largo de periodos posteriores

--

/*
WITH cohorte_usuario AS (
  SELECT
    user_id,
    DATE_TRUNC('month', MIN(fecha_evento)) AS mes_cohorte
  FROM eventos
  GROUP BY user_id
),
actividad AS (
  SELECT
    e.user_id,
    c.mes_cohorte,
    DATE_TRUNC('month', e.fecha_evento) AS mes_actividad
  FROM eventos e
  JOIN cohorte_usuario c
    ON e.user_id = c.user_id
  GROUP BY
    e.user_id,
    c.mes_cohorte,
    DATE_TRUNC('month', e.fecha_evento)
),
con_indice AS (
  SELECT
    mes_cohorte,
    -- En PostgreSQL; en otros motores usa TIMESTAMPDIFF o DATEDIFF según el dialecto
    (EXTRACT(YEAR FROM AGE(mes_actividad, mes_cohorte)) * 12
     + EXTRACT(MONTH FROM AGE(mes_actividad, mes_cohorte)))::INT AS mes_index,
    COUNT(DISTINCT user_id) AS usuarios_activos
  FROM actividad
  GROUP BY
    mes_cohorte,
    mes_index
),
tamano_cohorte AS (
  SELECT
    mes_cohorte,
    usuarios_activos AS total_cohorte
  FROM con_indice
  WHERE mes_index = 0
)
SELECT
  c.mes_cohorte,
  c.mes_index,
  c.usuarios_activos,
  t.total_cohorte,
  ROUND(c.usuarios_activos::NUMERIC / NULLIF(t.total_cohorte, 0) * 100, 2) AS pct_retencion
FROM con_indice c
JOIN tamano_cohorte t
  ON c.mes_cohorte = t.mes_cohorte
ORDER BY
  c.mes_cohorte,
  c.mes_index;


*/