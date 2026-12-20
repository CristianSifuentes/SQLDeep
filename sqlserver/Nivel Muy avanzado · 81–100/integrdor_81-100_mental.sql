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

use Musa;

select emp.Cargo, COUNT(distinct(emp.EmpleadoID)) from Empleados emp
INNER JOIN Sucursales suc 
on emp.SucursalID = emp.SucursalID
GROUP BY emp.Cargo
ORDER BY emp.Cargo;

select count(*) from Empleados;

-- las 3 ventas que superan el total > a 2340 ordenads por fecha de pedido
select top 3  dp.PedidoID, 
(dp.Cantidad * dp.PrecioUnitario) as total 
from DetallePedidos dp
INNER JOIN Pedidos pedidos 
on pedidos.PedidoID = dp.PedidoID
GROUP BY dp.PedidoID,dp.Cantidad,dp.PrecioUnitario, pedidos.FechaPedido
HAVING sum(dp.Cantidad * dp.PrecioUnitario) > 2340
ORDER BY pedidos.FechaPedido DESC;


-- las 3 ventas mas caras, quien la compro, quien la atendio y en que fecha

select top 3
emp.Nombre, 
emp.Apellido,
Cliente.Nombre, 
Cliente.Apellido,
pedido.FechaPedido,
SUM(detalle.Cantidad * detalle.PrecioUnitario) as Total
 from DetallePedidos detalle
INNER JOIN Pedidos pedido
on pedido.PedidoID = detalle.PedidoID
INNER JOIN Empleados emp
on emp.EmpleadoID = pedido.EmpleadoID
INNER join Clientes Cliente
on Cliente.ClienteID = pedido.ClienteID
GROUP BY emp.Nombre, 
emp.Apellido,
Cliente.Nombre, 
Cliente.Apellido,
pedido.FechaPedido
ORDER BY pedido.FechaPedido;

select count(*) from DetallePedidos;

select detalle.pedidoid, SUM(Cantidad * PrecioUnitario) from DetallePedidos  detalle
GROUP BY detalle.PedidoID
ORDER BY detalle.PedidoID;

select detalle.pedidoid,
(detalle.Cantidad * detalle.PrecioUnitario) as total, 
ROW_NUMBER() over (ORDER BY (detalle.Cantidad * detalle.PrecioUnitario) ) from DetallePedidos detalle
GROUP BY detalle.PedidoID, detalle.Cantidad, detalle.PrecioUnitario
order by detalle.pedidoid
;
--subquery
-- alias
-- ROW_NUMBER cuando el identificador no tiene ordern;

-- select * from (() as) ??
-- un conjunto de elementos