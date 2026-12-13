# Apuntes SQL · Musa, tienda online de arte (versión SQL Server)

> Versión de `apuntes.md` para **SQL Server (T-SQL)**. La normalización es igual en cualquier motor; lo que cambia son los tipos de datos y la sintaxis.

## Normalización (1FN → 2FN → 3FN)
Son reglas que se aplican **en orden** para evitar datos duplicados y errores al actualizar.

| FN | Elimina | Regla | Ejemplo |
|---|---|---|---|
| **1FN** | Grupos de columnas repetidos | Una celda, un solo valor | Producto1, Producto2… → tabla **DetallePedido** con una fila por producto |
| **2FN** | Dependencias parciales | Cada columna depende de la llave **completa** | En DetallePedido (PedidoID + ProductoID), el nombre y el precio de lista dependen solo del producto → van a **Productos** |
| **3FN** | Dependencias transitivas | Nada depende de algo que no sea la PK | Cliente → Ciudad → CP → tabla **CodigosPostales** |

- **2FN** solo aplica cuando la PK está formada por varias columnas.
- **El precio de lista va en Productos; el precio cobrado va en el detalle**, porque depende del pedido y del producto juntos.
- **Las tablas de referencia evitan errores de escritura:** "Buenos Aires" y "Bs. As." serían dos ciudades distintas para la base de datos.

## Tipos de datos en SQL Server

| Tipo | Para qué | Ejemplo |
|---|---|---|
| `INT` | Enteros: IDs, cantidades, stock | `SELECT 1500 AS entero;` |
| `DECIMAL(p,s)` / `NUMERIC(p,s)` | Decimales exactos (**dinero**). Son sinónimos | `CAST(1500.6789 AS DECIMAL(10,2))` → `1500.68` |
| `NVARCHAR(n)` | Texto con límite, **con soporte Unicode** (tildes, ñ) | `N'Bogotá'` |
| `NVARCHAR(MAX)` | Texto largo, hasta 2 GB | Descripciones, notas |
| `VARCHAR(n)` | Texto con límite, sin Unicode completo | Códigos como `'PINT-001'` |
| `BIT` | Verdadero o falso: guarda `1` / `0` | `SELECT CAST(1 AS BIT) AS activo;` |
| `DATE` | Fecha sin hora | `CAST('2024-06-27' AS DATE)` |
| `DATETIME2` | Fecha y hora (hasta 100 nanosegundos) | `CAST('2024-03-15 10:30:25' AS DATETIME2)` |

### Diferencias clave con PostgreSQL
| PostgreSQL | SQL Server | Nota |
|---|---|---|
| `INTEGER` | `INT` | |
| `NUMERIC(10,2)` | `DECIMAL(10,2)` | `NUMERIC` también funciona |
| `TEXT` | `NVARCHAR(MAX)` | ⚠ `TEXT` existe pero está **obsoleto**, no lo uses |
| `VARCHAR(n)` | `NVARCHAR(n)` | Usa `N'...'` en los literales para no perder acentos |
| `BOOLEAN` (`TRUE`/`FALSE`) | `BIT` (`1`/`0`) | No existen las palabras `TRUE`/`FALSE` como valores |
| `TIMESTAMP` | `DATETIME2` | ⚠ En SQL Server, `TIMESTAMP` **no es una fecha**: es un número de versión de fila (`ROWVERSION`) |
| `x::tipo` | `CAST(x AS tipo)` o `CONVERT(tipo, x)` | El operador `::` no existe |
| `CURRENT_DATE` | `CAST(GETDATE() AS DATE)` | `CURRENT_DATE` solo existe en las versiones más nuevas |
| `NOW()` | `GETDATE()` / `SYSDATETIME()` | `SYSDATETIMEOFFSET()` incluye la zona horaria |

### Conversiones
- **`CAST(x AS tipo)`** es el estándar SQL y funciona igual que en PostgreSQL.
- **`CONVERT(tipo, x, estilo)`** es propio de SQL Server y permite elegir el formato de las fechas. Por ejemplo, `CONVERT(VARCHAR(10), GETDATE(), 103)` devuelve `dd/mm/yyyy`.
- **`TRY_CAST(x AS tipo)`** devuelve `NULL` en lugar de error si la conversión falla. Es útil para limpiar datos de un CSV.

### Comportamiento ante errores
- **`DECIMAL` que no cabe:** da el error `Arithmetic overflow error`. Solo redondea los decimales que sobran.
- **`CAST('tipo de dato texto' AS VARCHAR(10))`:** recorta a `'tipo de da'` sin avisar.
- **`INSERT` de un texto más largo que la columna:** da el error `String or binary data would be truncated`.

### Aplicado a Musa
- **IDs, Cantidad, Stock** → `INT`. Para que el ID se genere solo: `INT IDENTITY(1,1) PRIMARY KEY`.
- **Precio, PrecioUnitario, Total** → `DECIMAL(10,2)`. Nunca `FLOAT` para dinero.
- **CodigoPais** → `CHAR(2)`
- **Nombres, Ciudad, Email** → `NVARCHAR(n)`, porque los datos tienen tildes (Bogotá, Perú, López).
- **Descripcion, Notas** → `NVARCHAR(MAX)`
- **Activo** → `BIT`
- **FechaIngreso, FechaRegistro** → `DATE`
- **FechaPedido** → `DATETIME2(0)`, es decir, sin fracciones de segundo.

## Diagrama
- `diagrama_er_musa.png`: **modelo lógico** normalizado con la tabla `CodigosPostales` (3FN).
- `diagrama_er_sqlserver.png`: **modelo físico**, el que existe en la base de SQL Server, con tipos reales, UNIQUE, CHECK y NULL.
