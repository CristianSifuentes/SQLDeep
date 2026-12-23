/* ========================================================================
   Ejercicio 39 · Nivel Medio · Precio cobrado vs precio actual
   ========================================================================

   Enunciado:
     Encuentra las líneas de detalle donde el precio cobrado (PrecioUnitario)
     es distinto del precio actual del producto. Muestra la diferencia.
     ¿Cuántas líneas son?

   Conceptos: Comparar columnas de tablas distintas

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 39
   ======================================================================== */
USE Musa;
GO

select * from Productos;

select detallepedido.PedidoID,
detallepedido.PrecioUnitario as monto_detalle_pedido,
productos.Precio as precio_producto
 from DetallePedidos detallepedido
INNER join Productos productos 
on productos.ProductoID = detallepedido.ProductoID;
-- Escribe tu solución aquí:


