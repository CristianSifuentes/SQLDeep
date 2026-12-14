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
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 89
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

--Conceptos: Auditoría de datos · FK compuesta · WITH NOCHECK

