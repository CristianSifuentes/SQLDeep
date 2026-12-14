/* ========================================================================
   Ejercicio 100 · Nivel Muy avanzado · Proyecto final: reporte mensual
   ========================================================================

   Enunciado:
     Crea dbo.usp_ReporteMensual @Anio, @Mes que valide el mes (error 50010
     con THROW si es inválido) y devuelva 3 resultados: 1) KPIs del mes:
     pedidos, ventas, ticket promedio, clientes distintos y clientes nuevos
     (primera compra en ese mes). 2) Top 3 sucursales del mes con sus ventas
     del mes anterior y la variación %. 3) Top 5 productos por importe con su
     participación % en el mes. Ejecútalo para febrero de 2024.

   Conceptos: Integrador: proc + CTE + ventanas + validación

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN;  …tu solución…  ROLLBACK;

   En PostgreSQL (el enunciado viene del cuadernillo de T-SQL):
     - TOP (n) no existe: usa LIMIT n al final de la consulta.
     - DATEFROMPARTS(a, m, d) → make_date(a, m, d); el primer día del mes →
       date_trunc('month', fecha).
     - Un PROCEDURE de PostgreSQL no devuelve resultados como un SELECT: para
       devolver filas crea una FUNCTION … RETURNS TABLE. CREATE PROCEDURE se
       ejecuta con CALL y sirve para lógica con COMMIT/ROLLBACK.
     - Las variables solo existen dentro de PL/pgSQL: DO $$ DECLARE v_x INT :=
       14; BEGIN … END $$; (sin @). Un SELECT suelto dentro de DO no muestra
       resultados: usa SELECT … INTO variable o RAISE NOTICE.
     - THROW 50001, 'mensaje', 1 → RAISE EXCEPTION 'mensaje' USING ERRCODE =
       'P0001';
     - GO no existe en PostgreSQL: cada sentencia termina en ;

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 100
   ======================================================================== */
-- Conéctate a la base musa. Si creaste las tablas con postgresql/01_crear_tablas.sql,
-- los nombres son los del enunciado (Pedidos, FechaPedido…; PostgreSQL los pasa a minúsculas).
-- Si usaste 03_crear_tablas_pgadmin.sql, usa snake_case (pedidos, fecha_pedido…).

-- Escribe tu solución aquí:


