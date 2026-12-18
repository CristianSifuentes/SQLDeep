/* ========================================================================
   Ejercicio 23 · Nivel Medio · Quién atendió a un cliente
   ========================================================================

   Enunciado:
     Para la clienta Catalina Vargas (ClienteID 100), muestra cada pedido con
     la fecha, el total y el nombre del empleado que la atendió.

   Conceptos: JOIN con Empleados

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 23
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:

--select * from Pedidos;
select Ped.PedidoID, Ped.FechaPedido, ped.Total, emp.Nombre from Clientes CTE
INNER JOIN Pedidos Ped on Ped.ClienteID = CTE.ClienteID
INNER join Empleados emp on emp.EmpleadoID = Ped.EmpleadoID
where cte.ClienteID = 100;

