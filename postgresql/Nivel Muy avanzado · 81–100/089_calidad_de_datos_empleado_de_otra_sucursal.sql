/* ========================================================================
   Ejercicio 89 · Nivel Muy avanzado · Calidad de datos: empleado de otra sucursal
   ========================================================================

   Enunciado:
     1) Por sucursal, cuenta los pedidos atendidos por un empleado que
     pertenece a OTRA sucursal y el porcentaje que representan. 2) Propón y
     crea una restricción que impida esto en los pedidos futuros sin validar
     los datos existentes. 3) Demuestra con TRY…CATCH que la restricción
     funciona.

   Conceptos: Auditoría de datos · FK compuesta · WITH NOCHECK

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TRY…CATCH → bloque PL/pgSQL BEGIN … EXCEPTION WHEN OTHERS THEN … END;
       con SQLSTATE y SQLERRM en lugar de ERROR_NUMBER() y ERROR_MESSAGE().
       Ojo: 547 en SQL Server = SQLSTATE 23514 (CHECK) o 23503 (FK); 2627 =
       23505 (UNIQUE).
     - SYSDATETIME() → NOW() o LOCALTIMESTAMP.
     - WITH NOCHECK → ADD CONSTRAINT … NOT VALID (no revisa las filas
       existentes).

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 89
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


