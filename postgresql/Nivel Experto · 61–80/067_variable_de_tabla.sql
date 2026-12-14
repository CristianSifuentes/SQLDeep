/* ========================================================================
   Ejercicio 67 · Nivel Experto · Variable de tabla
   ========================================================================

   Enunciado:
     Guarda en una variable de tabla los 10 productos más vendidos en
     unidades. Luego, cruzándola con Productos, marca cuáles tienen hoy menos
     stock que lo que se vendió en total ('Reponer').

   Conceptos: DECLARE @tabla TABLE

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 67
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


