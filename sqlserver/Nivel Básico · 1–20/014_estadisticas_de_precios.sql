/* ========================================================================
   Ejercicio 14 · Nivel Básico · Estadísticas de precios
   ========================================================================

   Enunciado:
     Muestra el precio mínimo, máximo y promedio de los productos. Redondea el
     promedio a 2 decimales.

   Conceptos: MIN · MAX · AVG · CAST

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 14
   ======================================================================== */
USE Musa;
GO

-- ========================================================================
-- TU INTENTO (comentado para que no se ejecute; queda como historial)
-- ========================================================================
/*
select 
pts.ProductoID,
pts.NombreProducto, 
 MAX(round(pts.Precio, 2)) from Productos pts
GROUP BY pts.ProductoID, pts.NombreProducto 
order by pts.ProductoID desc; 
-- Escribe tu solución aquí:

select * from Pedidos ped;
select * from Productos pds;
select 
max(pds.Precio) as max, 
MIN(pds.Precio) as min from productos pds;
*/

-- ========================================================================
-- CORRECCIÓN
-- ========================================================================
-- Qué estaba mal:
--   1. La primera consulta agrupa por producto: MAX de un solo producto es
--      su propio precio. Y ROUND ahí no cambia nada (ya tiene 2 decimales).
--   2. Faltaba el promedio.
-- MIN/MAX/AVG son funciones de AGREGACIÓN: muchas filas -> un valor.
-- Sin GROUP BY, toda la tabla es un solo grupo.

SELECT MIN(p.Precio)                     AS PrecioMinimo,
       MAX(p.Precio)                     AS PrecioMaximo,
       CAST(AVG(p.Precio) AS DECIMAL(10,2)) AS PrecioPromedio
FROM Productos p;
-- Resultado: 12.99 | 2299.99 | 236.61

-- ¿Por qué CAST y no ROUND? Compara:
-- SELECT AVG(Precio)                     AS SinRedondear,  -- 236.605384
--        ROUND(AVG(Precio), 2)           AS ConRound,      -- 236.610000 (redondea, pero sigue mostrando 6 decimales)
--        CAST(AVG(Precio) AS DECIMAL(10,2)) AS ConCast     -- 236.61     (redondea y cambia el tipo)
-- FROM Productos;
