/* ========================================================================
   Ejercicio 95 · Nivel Muy avanzado · Reserva de stock sin sobreventa
   ========================================================================

   Enunciado:
     Dos cajeros venden la última unidad al mismo tiempo. Crea
     dbo.usp_ReservarStock @ProductoID, @Cantidad que nunca deje vender más de
     lo que hay, incluso con concurrencia. Si no alcanza, lanza el error
     50002. Pruébalo reservando 5 unidades del producto 14 y luego 100.

   Conceptos: Concurrencia · UPDATE atómico · condiciones de carrera

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - Un PROCEDURE de PostgreSQL no devuelve resultados como un SELECT: para
       devolver filas crea una FUNCTION … RETURNS TABLE. CREATE PROCEDURE se
       ejecuta con CALL y sirve para lógica con COMMIT/ROLLBACK.
     - TRY…CATCH → bloque PL/pgSQL BEGIN … EXCEPTION WHEN OTHERS THEN … END;
       con SQLSTATE y SQLERRM en lugar de ERROR_NUMBER() y ERROR_MESSAGE().
       Ojo: 547 en SQL Server = SQLSTATE 23514 (CHECK) o 23503 (FK); 2627 =
       23505 (UNIQUE).
     - THROW 50001, 'mensaje', 1 → RAISE EXCEPTION 'mensaje' USING ERRCODE =
       'P0001';
     - @@ROWCOUNT → GET DIAGNOSTICS v_filas = ROW_COUNT; (o la variable FOUND)
       dentro de PL/pgSQL.
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 95
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


