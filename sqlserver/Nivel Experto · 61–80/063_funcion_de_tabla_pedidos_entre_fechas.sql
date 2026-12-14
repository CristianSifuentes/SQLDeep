/* ========================================================================
   Ejercicio 63 · Nivel Experto · Función de tabla: pedidos entre fechas
   ========================================================================

   Enunciado:
     Crea la función con valor de tabla dbo.fn_PedidosCliente(@ClienteID,
     @Desde, @Hasta) que devuelva los pedidos del cliente entre esas fechas,
     ambas incluidas. Pruébala con el cliente 81 en 2024 y luego úsala con
     CROSS APPLY para ver los pedidos de diciembre 2024 de todos los clientes
     Corporativos.

   Conceptos: Inline TVF · CROSS APPLY

   ⚠ Modifica la base. Practica así para no perder datos:
       BEGIN TRAN;  …tu solución…  ROLLBACK;
     Si algo quedó cambiado, recarga la base:
       docker exec musa-sqlserver bash /scripts/cargar.sh

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 63
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


