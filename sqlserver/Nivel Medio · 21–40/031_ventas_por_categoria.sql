/* ========================================================================
   Ejercicio 31 · Nivel Medio · Ventas por categoría
   ========================================================================

   Enunciado:
     Calcula el importe vendido por categoría usando el detalle (Cantidad ×
     PrecioUnitario), sin pedidos cancelados.

   Conceptos: JOIN de 4 tablas

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 31
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:




select * from Categorias categoria;

-- select 
-- (detallepedidos.Cantidad * detallepedidos.PrecioUnitario ) as ImportePorCategoria, 
-- pedidos.PedidoID,
-- categorias.CategoriaID
-- from DetallePedidos detallepedidos
-- INNER JOIN Pedidos pedidos on pedidos.PedidoID = detallepedidos.PedidoID
-- INNER JOIN Productos productos on productos.ProductoID = detallepedidos.ProductoID
-- INNER join Categorias categorias on categorias.CategoriaID = productos.CategoriaID
-- where pedidos.Estado != 'Cancelados'
-- GROUP BY  categorias.CategoriaID, detallepedidos.Cantidad, detallepedidos.PrecioUnitario
-- ORDER BY  categorias.CategoriaID, detallepedidos.Cantidad, detallepedidos.PrecioUnitario;



-- select * from Productos productos;
-- select * from Pedidos pedidos;
-- select * from DetallePedidos detalle;

select Categorias.CategoriaID, Categorias.NombreCategoria, sum(detalle.Cantidad * detalle.PrecioUnitario) as TotalPorCategoria
from Categorias Categorias 
inner join Productos prod on Categorias.CategoriaID = prod.CategoriaID
INNER JOIN DetallePedidos detalle on detalle.ProductoID = prod.ProductoID
INNER JOIN Pedidos pedido on pedido.PedidoID = detalle.PedidoID
where pedido.Estado != 'Cancelados'
GROUP BY Categorias.CategoriaID,  Categorias.NombreCategoria
ORDER BY Categorias.CategoriaID,  Categorias.NombreCategoria ;



-- select 
-- suc.PaisID, pais.NombrePais, SUM(ped.Total) as TotalPorSucursal
-- from Pedidos ped INNER JOIN Sucursales suc on suc.SucursalID = ped.SucursalID
-- INNER join Paises pais on pais.PaisID = suc.PaisID
-- where ped.Estado != 'Cancelados'
-- GROUP BY suc.PaisID, pais.NombrePais
-- ORDER BY suc.PaisID, pais.NombrePais;

select * from [dbo].[Categorias];
select * from Paises;


-- 1	Pintura - importe 
-- 2	Escultura - importe
-- 3	Fotografía - importe 
-- 4	Materiales de Arte - importe 
-- 5	Cerámica - importe 
-- 6	Libros de Arte - importe 
-- 7	Grabado y Serigrafía - importe 
-- 8	Ilustración y Láminas - importe 
-- 9	string - importe 
-- 10	string - importe 
-- 11	string - importe 
-- sin pedidos cancelados

