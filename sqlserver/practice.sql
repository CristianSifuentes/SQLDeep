--    Pregunta de negocio:
--      "Dame la ficha 2024 de las sucursales de Sudamérica y Centroamérica:
--       cuánto vendieron, a cuántos clientes, cuántos pedidos vinieron de
--       clientes de OTRO país, el ticket promedio, qué parte del total del año
--       representan, y cuántos de sus empleados no vendieron nada.
--       Quiero ver las 10 que más vendieron."


--       "Dame la ficha 2024 de las sucursales de sudamerica y centro america"
--       "Cuanto vendieron"

--    Cada línea marcada con [Ej. N] usa un concepto del ejercicio N.

select * from Pedidos pedidos 
inner join DetallePedidos detallepedidos
on detallepedidos.PedidoID = pedidos.PedidoID
INNER JOIN Sucursales sucursal
on sucursal.SucursalID = pedidos.SucursalID;

select * from Sucursales;