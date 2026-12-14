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
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 95
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

-- Concurrencia · UPDATE atómico · condiciones de carrera


