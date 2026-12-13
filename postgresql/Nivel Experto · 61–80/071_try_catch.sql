/* ========================================================================
   Ejercicio 71 · Nivel Experto · TRY…CATCH
   ========================================================================

   Enunciado:
     Intenta insertar en el pedido 1 una línea del producto 30 con Cantidad =
     0 dentro de una transacción con TRY…CATCH. En el CATCH, deshaz la
     transacción y muestra el número, la línea y el mensaje del error.

   Conceptos: TRY…CATCH · ERROR_*()

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - BEGIN TRAN / COMMIT / ROLLBACK → BEGIN; … COMMIT; o ROLLBACK;
     - TRY…CATCH → bloque PL/pgSQL BEGIN … EXCEPTION WHEN OTHERS THEN … END;
       con SQLSTATE y SQLERRM en lugar de ERROR_NUMBER() y ERROR_MESSAGE().
       Ojo: 547 en SQL Server = SQLSTATE 23514 (CHECK) o 23503 (FK); 2627 =
       23505 (UNIQUE).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 71
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


