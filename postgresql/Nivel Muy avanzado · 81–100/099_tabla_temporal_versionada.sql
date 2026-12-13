/* ========================================================================
   Ejercicio 99 · Nivel Muy avanzado · Tabla temporal versionada
   ========================================================================

   Enunciado:
     Crea dbo.ListaPrecios (ProductoID, Precio) como tabla temporal versionada
     por el sistema (SYSTEM_VERSIONING), cárgala desde Productos, cambia el
     precio del producto 1 dos veces y consulta todo su historial con FOR
     SYSTEM_TIME ALL.

   Conceptos: Temporal tables · FOR SYSTEM_TIME

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - PostgreSQL no tiene tablas temporales versionadas nativas: crea una
       tabla de historial y un trigger AFTER UPDATE que copie la fila anterior
       con sus fechas de validez.

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 99
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


