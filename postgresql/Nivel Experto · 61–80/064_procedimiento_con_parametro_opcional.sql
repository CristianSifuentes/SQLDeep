/* ========================================================================
   Ejercicio 64 · Nivel Experto · Procedimiento con parámetro opcional
   ========================================================================

   Enunciado:
     Crea dbo.usp_VentasPorSucursal @Anio INT, @SucursalID INT = NULL. Si no
     se pasa la sucursal, debe devolver todas. Ejecútalo para 2024 sin
     sucursal y luego solo para la sucursal 8.

   Conceptos: CREATE PROCEDURE · parámetros por defecto

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - DATEFROMPARTS(a, m, d) → make_date(a, m, d); el primer día del mes →
       date_trunc('month', fecha).
     - Un PROCEDURE de PostgreSQL no devuelve resultados como un SELECT: para
       devolver filas crea una FUNCTION … RETURNS TABLE. CREATE PROCEDURE se
       ejecuta con CALL y sirve para lógica con COMMIT/ROLLBACK.
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 64
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


