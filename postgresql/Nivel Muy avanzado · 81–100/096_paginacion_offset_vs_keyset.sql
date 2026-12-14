/* ========================================================================
   Ejercicio 96 · Nivel Muy avanzado · Paginación: OFFSET vs keyset
   ========================================================================

   Enunciado:
     Pagina los pedidos del más reciente al más antiguo, de 10 en 10. 1) Obtén
     la página 3 con OFFSET/FETCH. 2) Obtén la misma página con paginación por
     clave (keyset), usando la fecha y el ID del último pedido de la página 2.
     Explica por qué keyset escala mejor.

   Conceptos: OFFSET … FETCH · keyset pagination

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.
     - OFFSET … FETCH NEXT n ROWS ONLY también funciona en PostgreSQL; la
       forma habitual es LIMIT n OFFSET m.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 96
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


