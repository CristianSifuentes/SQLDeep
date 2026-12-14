/* ========================================================================
   Ejercicio 82 · Nivel Muy avanzado · Rachas de compra (gaps & islands)
   ========================================================================

   Enunciado:
     Para cada cliente, encuentra sus rachas de meses CONSECUTIVOS con al
     menos una compra (sin cancelados). Muestra las rachas de 2 o más meses,
     de la más larga a la más corta.

   Conceptos: Gaps & islands · ROW_NUMBER

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 82
   ======================================================================== */
USE Musa;
GO
-- los gaps tambien llamados huecos o brechas, son los valores o intervalos
-- faltantes dentro de una secuencia ordenada de numeros, fechas o rangos
-- suelen estudiarse junto con las islas (islands), que son las secuencias consecutivas sin 
-- interrupciones que quedan entre esos huecos.

-- por lo general se resuelven con funciones de ventana (ROW_NUMBER, LAG, LEAD), para comparar
-- comparar cada fila con la anterior o siguiente y detectar donde se rompe la secuencia.
-- Escribe tu solución aquí:


select 
PedidoID as inicio_gap,
LEAD(PedidoID) over (ORDER BY PedidoID) as fin_siguiente_bloque,
LEAD(PedidoID) over (ORDER BY PedidoID) - PedidoID - 1 as cantidad_faltante
 from Pedidos 
where LEAD(PedidoID) over (ORDER BY PedidoID) - PedidoID > 1;
