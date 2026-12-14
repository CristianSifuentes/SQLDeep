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
-- RFM -> Recency, Frecuency y Mandatory, utilizando NTILE y 
-- tablas temporales (#temporal), la mejor practica es dividir el proceso en dos fases:
-- agrupar las transacciones en una tabla temporal local y 
-- uego aplicar la funcion de ventala NTILE(5) para asignar el puntaje del 1 al 5.


--- Estos tres conceptos suelen aparecer juntos cuando se contruye un analisis de segmentacion
-- de clientes en SQL (especialmente en SQL Server)

-- 1.- RFM .- Recencia, Frecuencia y Valor monetario

-- es una metodologia de marketing y analisis de datos para clasificar a los clientes segun 
--- su comportamiento de compra:

-- * R (Recency / REcencia):
-- ¿Hace cuanto tiempo hizo su ultima compra?
-- menor tiempo = mejor cliente

-- (Frequency / Frecuencia) ¿Cuantas veces he comprado en un periodo?
-- mas compras = mejor cliente

-- M (Monetary / Valor monetario): ¿Cuanto dinero ha gastado en total?
--- Mayor gasto = mejor cliente

-- 2 NTILE()
-- Es una funcion d eventana (Window Function) en SQL que divide un conjunto de resultados ordenados en un numero 
-- especifco de grupos (cubetas o percentiles)
-- de tanaño casi identico.


-- 3,.- # Temporal (Tablas temporales locales)
-- # indica una tabla teporal local que vive en la base de datos del sistena (tempdb)


