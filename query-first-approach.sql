

--Catalogos (no tiene relacion con otras tablas)
select * from Paises;
select * from TiposCliente;
select * from categorias;
--
select * from sucursales;
select * from productos;
--
select 
cte.ClienteID,
cte.Nombre,
cte.ap

 from clientes cte;
select * from empleados;

-- core de pedidos
select 
p.PedidoID,
p.ClienteID,
p.SucursalID,
p.EmpleadoID,
p.FechaPedido,
p.Estado,
p.Total,
p.Notas
 from pedidos p;
 
 select 
 dp.DetalleID,
 dp.PedidoID, 
 dp.ProductoID, 
 dp.Cantidad, 
 dp.PrecioUnitario 
 from detallepedidos dp;