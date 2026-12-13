/* ========================================================================
   Ejercicio 69 · Nivel Experto · WHILE: calendario de meses
   ========================================================================

   Enunciado:
     Con un bucle WHILE llena una variable de tabla con los 12 meses de 2024.
     Luego muestra, para la Sucursal La Paz (ID 16), los pedidos y las ventas
     de cada mes, incluidos los meses en cero.

   Conceptos: WHILE · LEFT JOIN a calendario

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - ISNULL(a, b) → COALESCE(a, b).
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.
     - WHILE → WHILE condición LOOP … END LOOP; (dentro de DO $$ … $$). Para
       generar meses o días es más simple generate_series().

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 69
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


