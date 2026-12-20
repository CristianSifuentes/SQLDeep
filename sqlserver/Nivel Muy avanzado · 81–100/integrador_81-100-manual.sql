-- diseñar antes de escribir

-- > anio, mes 
-- < sale varios resultados
use Musa;
if SCHEMA_ID(N'lab') is NULL
   EXEC (N'CREATE SCHEMA lab');
go

CREATE OR ALTER PROCEDURE lab.usp_ReporteEjecutivo
  @anio int, @mes int, @Json NVARCHAR(max) = null OUTPUT
as

if @anio is null or @mes is null or @mes not BETWEEN 1 and 12 OR @anio not BETWEEN 2000 and 2100
   THROW 50000, N'P invalidos', 1;

declare @inicio date =  DATEFROMPARTS(@anio, @mes, 1);
declare @fin date = DATEADD(MONTH, 1, @inicio);
DECLARE @inicioAnio  date =DATEFROMPARTS(@anio, 1,1);
declare @iniPrev  date = DATEADD(MONTH, -1, @inicio);
declare @inicioAA date = DATEADD(YEAR, -1, @inicio);
declare @finAA  Date = DATEADD(YEAR, -1, @fin);
declare @pedidos BIT = 0;
declare @pedidoAA BIT = 0;
declare @clientes int = 0;
declare @mediana  DECIMAL = 0.0;
declare @nuevos int = 0;
select 
Pedidos.PedidoID, 
Pedidos.ClienteID,
Pedidos.SucursalID, 
Pedidos.EmpleadoID, 
Pedidos.FechaPedido,
Pedidos.Total
into #V
 from pedidos Pedidos
where Pedidos.Estado <> N'Cancelado' and Pedidos.FechaPedido < @fin;
create CLUSTERED INDEX IX_V on #V (FechaPedido, PedidoID);
-- sin indie, es un monton de filas sin orden (un heap),
-- par encontrar los pedidos de febrero, SQL Server tiene que revisar todas las tablas
-- table scan
-- con un indice, las filas quedan organizadas por fecha, como un 
-- directorio telefonico por apellido, 
-- Clustered index seek
 select * from #V;


--Key Performance Indicator o indicador clave de rendimiento 
select 
@pedidos = 
SUM(case when v.FechaPedido >= @inicio then 1 else 0 end),
@pedidoAA =
sum(case when v.FechaPedido >= @inicioAA and v.FechaPedido < @finAA then 1 else 0 end ),
@clientes = COUNT(DISTINCT CASE WHEN v.FechaPedido >= @inicio THEN v.ClienteID END)
from #V v;

-- within group -> clausula que se usa junto con ciertas funciones
-- de agregacion para ordenar las filas dentro de cada grupo antes de calcular el resultado
select top 1 @mediana = PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY v.Total) over ()  
from #V v where v.FechaPedido >= @inicio;

-- SELECT funcion_agregada(argumentos) WITHIN GROUP (ORDER BY columna_o_expresion)
-- FROM tabla
-- GROUP BY otra_columna;

select 
top 3 suc.NombreSucursal, 
sum(case when v.FechaPedido >= @inicio then v.Total else 0 end) as ventasmes,
sum(case when v.FechaPedido < @inicio then v.Total else 0 end) as Ventasmesnaterior
 from #V v join Sucursales suc 
on v.SucursalID = suc.SucursalID
where v.FechaPedido >= @iniPrev 
GROUP BY suc.NombreSucursal order by 2 desc;

--La función CHOOSE en SQL Server (Transact-SQL) devuelve el elemento ubicado en la posición indicada (índice basado en 1) de una lista de valores





select @nuevos = COUNT(*) from (
select ClienteID from #v GROUP BY ClienteID HAVING min(FechaPedido) >= @inicio) n;


gO

 EXEC lab.usp_ReporteEjecutivo @anio = 2025, @mes = 2;
