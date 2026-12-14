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
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 100
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
-- ntegrador: proc + CTE + ventanas + validación


