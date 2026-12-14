/* ========================================================================
   Ejercicio 65 · Nivel Experto · Parámetros de salida
   ========================================================================

   Enunciado:
     Crea dbo.usp_ResumenCliente @ClienteID, @NumPedidos OUTPUT, @TotalGastado
     OUTPUT, @UltimoPedido OUTPUT. Ejecútalo para el cliente 33 y muestra los
     valores devueltos.

   Conceptos: OUTPUT parameters

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - ISNULL(a, b) → COALESCE(a, b).
     - Un PROCEDURE de PostgreSQL no devuelve resultados como un SELECT: para
       devolver filas crea una FUNCTION … RETURNS TABLE. CREATE PROCEDURE se
       ejecuta con CALL y sirve para lógica con COMMIT/ROLLBACK.
     - Parámetros OUTPUT → parámetros OUT o INOUT en la función o el
       procedimiento.
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 65
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


