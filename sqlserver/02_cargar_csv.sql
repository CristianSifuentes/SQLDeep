-- TiendaLatam · carga de los CSV (convertidos a UTF-16 en /tmp/csv16 por cargar.sh)
-- KEEPIDENTITY: respeta los IDs del CSV en vez de generar nuevos.
-- En Linux BULK INSERT no soporta CODEPAGE: se usa UTF-16 (widechar) para conservar tildes y ñ. FIRSTROW 2 salta el encabezado.

USE TiendaLatam;
GO

BULK INSERT Paises         FROM '/tmp/csv16/01_Paises.csv'         WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT Categorias     FROM '/tmp/csv16/02_Categorias.csv'     WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT TiposCliente   FROM '/tmp/csv16/03_TiposCliente.csv'   WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT Sucursales     FROM '/tmp/csv16/04_Sucursales.csv'     WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT Empleados      FROM '/tmp/csv16/05_Empleados.csv'      WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT Clientes       FROM '/tmp/csv16/06_Clientes.csv'       WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT Productos      FROM '/tmp/csv16/07_Productos.csv'      WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT Pedidos        FROM '/tmp/csv16/08_Pedidos.csv'        WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
BULK INSERT DetallePedidos FROM '/tmp/csv16/09_DetallePedidos.csv' WITH (FORMAT='CSV', FIRSTROW=2, DATAFILETYPE='widechar', KEEPIDENTITY, TABLOCK);
GO

-- Verificación: filas por tabla
SELECT 'Paises' AS Tabla, COUNT(*) AS Filas FROM Paises
UNION ALL SELECT 'Categorias', COUNT(*) FROM Categorias
UNION ALL SELECT 'TiposCliente', COUNT(*) FROM TiposCliente
UNION ALL SELECT 'Sucursales', COUNT(*) FROM Sucursales
UNION ALL SELECT 'Empleados', COUNT(*) FROM Empleados
UNION ALL SELECT 'Clientes', COUNT(*) FROM Clientes
UNION ALL SELECT 'Productos', COUNT(*) FROM Productos
UNION ALL SELECT 'Pedidos', COUNT(*) FROM Pedidos
UNION ALL SELECT 'DetallePedidos', COUNT(*) FROM DetallePedidos;
GO
