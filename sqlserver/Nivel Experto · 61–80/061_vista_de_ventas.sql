/* ========================================================================
   Ejercicio 61 · Nivel Experto · Vista de ventas
   ========================================================================

   Enunciado:
     Crea la vista dbo.vw_VentasDetalle con una fila por línea vendida:
     PedidoID, FechaPedido, Estado, ClienteID, Cliente (nombre completo),
     Sucursal, PaisSucursal, Producto, Categoria, Cantidad, PrecioUnitario y
     Subtotal. Luego úsala para obtener las ventas por categoría.

   Conceptos: CREATE VIEW

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 61
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


