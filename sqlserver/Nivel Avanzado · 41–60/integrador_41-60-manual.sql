/*
    41  CTE (WITH)                    51  EXISTS + NOT EXISTS
    42  ROW_NUMBER · PARTITION BY     52  INTERSECT
    43  RANK · DENSE_RANK             53  EXCEPT
    44  SUM() OVER (ORDER BY)         54  UNION vs UNION ALL
    45  LAG                           55  PIVOT (SUM)
    46  LEAD                          56  PIVOT (COUNT)
    47  AVG() OVER · ROWS BETWEEN     57  ROLLUP · GROUPING()
    48  SUM() OVER () · % del total   58  GROUPING SETS · GROUPING_ID
    49  NTILE                         59  CROSS APPLY · TOP por grupo
    50  EXISTS correlacionado         60  STRING_AGG

*/

--


/*Un EXISTS correlacionado en SQL es el uso del 
operador EXISTS junto con una subconsulta que hace referencia a columnas de la consulta externa, devolviendo TRUE en cuanto encuentra al menos una fila coincidente para cada fila evaluada. No devuelve datos por sí mismo; solo responde a la pregunta: «¿existe un registro relacionado para esta fila?»*/


/*
LEAD() es una función de ventana 
(analítica) en SQL que te permite leer 
el valor de una fila posterior dentro del 
mismo conjunto de resultados, sin hacer 
autocombinaciones (self-joins).
*/


-- Combinar una CTE (WITH) con EXISTS / NOT EXISTS en SQL sirve para preparar 
--primero un conjunto de datos con nombre y legible, y luego comprobar si existen 
--(o no) coincidencias en él dentro de una consulta principal o de comprobación


-- En SQL, ROW_NUMBER() OVER (PARTITION BY ... ORDER BY ...) 
-- es una función de ventana que asigna un número 
-- consecutivo (1, 2, 3…) a cada fila, reiniciando el contador en 1 cada vez que cambia el grupo definido por PARTITION BY



-- En SQL, RANK() y DENSE_RANK() son funciones de ventana para asignar posiciones tras un empate, y la diferencia clave está en si saltan números después de un empate o no:
-- • RANK(): deja huecos. Si dos filas empatan en el 1, la siguiente recibe el 3 (se salta el 2).
-- • DENSE_RANK(): no deja huecos. Si dos filas empatan en el 1, la siguiente recibe el 2.


-- SUM() OVER (ORDER BY ...) es una función de ventana en SQL que calcula una 
-- suma acumulada (running total) fila por fila sin colapsar ni agrupar los registros.
-- A diferencia de SUM() con GROUP BY —que junta varias filas en una sola—, OVER (ORDER BY ...) mantiene todas las filas originales y agrega una columna donde cada registro muestra la suma de su valor más los anteriores según el orden indicado.
