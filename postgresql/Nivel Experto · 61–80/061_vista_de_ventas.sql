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
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - CREATE OR ALTER VIEW → CREATE OR REPLACE VIEW.
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 61
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


