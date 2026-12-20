-- pivot dinamico, es una tecnica para transformar filas en columnas cuando no conoces
-- de antemano que valores (ni cuantas columnas) tendrá el resultado, contruyendo
-- y ejecutando la consulta en tiempo de ejecucion

-- mientras que un PIVOT normal, exige escribir la lista de columnas de forma fija
-- por ejemplo IN([Enero], [Febrero], [Marzo]), el enfoque dinamico,
-- consulta primero lovs valores distintos de tus datos, anrma el texto 
-- de la consulta con esos nombres y los ejecuta.


-- Calidad de datos mediante una clave foranea (FK) compuesta en una tabla temporal versiona,
-- debes garantizar la nintehridad refeencial tnto en la tabla como en su historial de cambios
-- Una tabla temporal versionada por el sistema (como en SQL SErver o Db2) rastrea automaticamente los cambios
-- de estado en una tanla de historial paralela. si en bargo, las bases de datos aplivan restricciones
-- estrictas sobre las caves forareas en estos entornos para evitar inconsittencias historicas.

-- PERCENTILE_CONT, calcula un percentil interpolado, por ejemplo, la mediana con 0.5, 
-- apartir de una distribucio continua, ignorando valores null. Si el percentil no cabe exacto en un dato,
-- interpola loinealmente entre los valores cercanos, por lo que el resultado puede no existir en la tabla 
-- a diferencia de (PERCENTILE_DISC)


-- el problema clasico de haps and islands
-- huecos e islas, en sql consiste en 
-- agrupar seciencias contignuas de datos (islas) que estan separadas por
-- interrupciones (huecos). aunque el metodo mas habitual usa ROW_NUMBER, 
-- TAMBIEN SE PUEDE RESOLVER COMBINANDO FIRST_VALUE() Y LAST_VALUE() PARA 
-- DETECTAR LOS LIMITES EXACTOS DE CADS BLOQUE CONTOINUO