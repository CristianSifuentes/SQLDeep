/* ========================================================================
   Ejercicio 16 · Nivel Básico · Valor del inventario
   ========================================================================

   Enunciado:
     Calcula el valor del inventario de cada producto (Precio × Stock) y
     muestra los 10 de mayor valor.

   Conceptos: Columnas calculadas

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 16
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:


create table #ValorInventario
(
  ProductoID int PRIMARY KEY,
  ValorInvemtario DECIMAL
);
insert into #ValorInventario
select 
pts.ProductoID, (pts.Precio * pts.Stock) as valor_inventario
from Productos pts order by ProductoID
create table #TempFormar
(
  ProductoID int PRIMARY key,
  ValorInventarioS VARCHAR
)


--SELECT '$' + CONVERT(VARCHAR, CAST(12345 AS MONEY), 1); -- Resultado: $12,345.00


-- INSERT INTO #TempUsuarios (Id, Nombre)
-- VALUES (1, 'Ana'), (2, 'Luis');


-- insert 
-- #ValorInventario  
-- into #TempFormar
--select top(5) *, vi.ProductoID,  '$' +  CONVERT(VARCHAR, CAST(vi.ValorInvemtario as MONEY), 1)) from #ValorInventario vi order by ValorInvemtario DESC;

select top 10
vinv.ProductoID, 
vinv.ValorInvemtario, 
'$' + CONVERT(VARCHAR(20), vinv.ValorInvemtario, 1) as  monto_formateado
from #ValorInventario vinv ORDER by  vinv.ValorInvemtario desc;

drop table #ValorInventario;
drop table #TempFormar;