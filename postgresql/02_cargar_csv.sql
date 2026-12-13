-- Musa · carga de los CSV en PostgreSQL
-- Versión educativa de sqlserver/02_cargar_csv.sql (NO se ha ejecutado).
--
-- Cómo se ejecuta (desde la carpeta SQLDeep, conectado a la base musa):
--     psql -d musa -f postgresql/02_cargar_csv.sql
--
-- \copy vs COPY:
--   \copy  lo ejecuta psql: lee el archivo desde TU computadora. No necesita permisos especiales.
--   COPY   lo ejecuta el servidor: el archivo debe estar en la máquina del servidor
--          (por ejemplo, dentro del contenedor Docker) y requiere ser superusuario
--          o tener el rol pg_read_server_files.
--   \copy es un comando de psql: va en UNA sola línea y no termina en ;
--
-- Comparado con el BULK INSERT de SQL Server en Linux, aquí no hacen falta trucos:
--   - ENCODING 'UTF8' lee las tildes directamente (en SQL Server hubo que convertir a UTF-16).
--   - El formato CSV acepta los saltos de línea CRLF de Windows (el \r no queda pegado).
--   - HEADER salta el encabezado, incluido el BOM UTF-8 que traen los archivos.
--   - Un campo vacío sin comillas se guarda como NULL (Pedidos.Notas).
--   - BOOLEAN acepta los valores 1 / 0 de la columna Activo.

-- ===== Carga en orden de capas (primero los padres, por las FK) =====
\copy Paises         FROM 'cvs/01_Paises.csv'         WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy Categorias     FROM 'cvs/02_Categorias.csv'     WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy TiposCliente   FROM 'cvs/03_TiposCliente.csv'   WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy Sucursales     FROM 'cvs/04_Sucursales.csv'     WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy Empleados      FROM 'cvs/05_Empleados.csv'      WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy Clientes       FROM 'cvs/06_Clientes.csv'       WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy Productos      FROM 'cvs/07_Productos.csv'      WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy Pedidos        FROM 'cvs/08_Pedidos.csv'        WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')
\copy DetallePedidos FROM 'cvs/09_DetallePedidos.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8')

-- Alternativa con COPY (lado servidor), si los CSV estuvieran montados en /csv dentro del contenedor:
-- COPY Paises FROM '/csv/01_Paises.csv' WITH (FORMAT csv, HEADER true, ENCODING 'UTF8');

-- ===== Ajustar los contadores IDENTITY =====
-- Equivale al KEEPIDENTITY de SQL Server, pero al revés:
-- como cargamos los IDs del CSV a mano, el contador interno (secuencia) sigue en 1.
-- Sin este paso, el próximo INSERT intentaría usar PedidoID = 1 y fallaría por PK duplicada.
SELECT setval(pg_get_serial_sequence('paises',         'paisid'),        (SELECT MAX(PaisID)        FROM Paises));
SELECT setval(pg_get_serial_sequence('categorias',     'categoriaid'),   (SELECT MAX(CategoriaID)   FROM Categorias));
SELECT setval(pg_get_serial_sequence('tiposcliente',   'tipoclienteid'), (SELECT MAX(TipoClienteID) FROM TiposCliente));
SELECT setval(pg_get_serial_sequence('sucursales',     'sucursalid'),    (SELECT MAX(SucursalID)    FROM Sucursales));
SELECT setval(pg_get_serial_sequence('empleados',      'empleadoid'),    (SELECT MAX(EmpleadoID)    FROM Empleados));
SELECT setval(pg_get_serial_sequence('clientes',       'clienteid'),     (SELECT MAX(ClienteID)     FROM Clientes));
SELECT setval(pg_get_serial_sequence('productos',      'productoid'),    (SELECT MAX(ProductoID)    FROM Productos));
SELECT setval(pg_get_serial_sequence('pedidos',        'pedidoid'),      (SELECT MAX(PedidoID)      FROM Pedidos));
SELECT setval(pg_get_serial_sequence('detallepedidos', 'detalleid'),     (SELECT MAX(DetalleID)     FROM DetallePedidos));
-- (los nombres van en minúsculas porque PostgreSQL guardó las tablas y columnas así)

-- ===== Verificación: filas por tabla =====
SELECT 'Paises' AS tabla, COUNT(*) AS filas FROM Paises
UNION ALL SELECT 'Categorias',     COUNT(*) FROM Categorias
UNION ALL SELECT 'TiposCliente',   COUNT(*) FROM TiposCliente
UNION ALL SELECT 'Sucursales',     COUNT(*) FROM Sucursales
UNION ALL SELECT 'Empleados',      COUNT(*) FROM Empleados
UNION ALL SELECT 'Clientes',       COUNT(*) FROM Clientes
UNION ALL SELECT 'Productos',      COUNT(*) FROM Productos
UNION ALL SELECT 'Pedidos',        COUNT(*) FROM Pedidos
UNION ALL SELECT 'DetallePedidos', COUNT(*) FROM DetallePedidos;
-- Resultado esperado: 12, 8, 4, 20, 40, 100, 39, 200, 597
