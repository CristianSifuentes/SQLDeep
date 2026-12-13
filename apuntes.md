# Apuntes SQL · Musa (tienda online de arte)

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

## Tipos de datos en PostgreSQL

| Tipo | Para qué | Ejemplo |
|---|---|---|
| `INTEGER` | Enteros: IDs, cantidades, stock | `SELECT 1500 AS entero;` |
| `NUMERIC(p,s)` | Decimales exactos (**dinero**). p = dígitos totales, s = decimales | `CAST(1500.6789 AS NUMERIC(10,2))` → `1500.68` |
| `TEXT` | Texto sin límite de longitud | `'hola'` |
| `VARCHAR(n)` | Texto con máximo n caracteres: email, código | `'abc'::VARCHAR(10)` |
| `BOOLEAN` | Verdadero o falso: `Activo` | `TRUE` / `FALSE` → PostgreSQL muestra `t` / `f` |
| `DATE` | Fecha sin hora | `'2024-06-27'::DATE`, `CURRENT_DATE` |
| `TIMESTAMP` | Fecha y hora | `'2024-03-15 10:30:25'::TIMESTAMP`, `NOW()` |

- **Convertir un tipo en otro:** `CAST(x AS tipo)` o la forma corta de PostgreSQL, `x::tipo`.
- **Nombrar columnas:** usa `AS alias` para que el resultado tenga un nombre legible.

### Correcciones al texto de la clase
- **No son "seis tipos":** la lista tiene **siete**.
- **`NUMERIC` no "falla silenciosamente":** si el número no cabe, PostgreSQL da el error `numeric field overflow`. Solo redondea los decimales que sobran.
- **`VARCHAR(n)` recorta solo con `CAST`:** al hacer `INSERT` de un texto más largo en una columna `VARCHAR(10)`, PostgreSQL da error (`value too long`).
- **Precisión de `TIMESTAMP`:** llega a microsegundos, no a segundos.
- **`NOW()`** devuelve `TIMESTAMPTZ`, es decir, fecha y hora con zona horaria.

### Aplicado a Musa
- **IDs, Cantidad, Stock** → `INTEGER`
- **Precio, PrecioUnitario, Total** → `NUMERIC(10,2)`. Nunca `FLOAT` para dinero.
- **CodigoPais** → `CHAR(2)` o `VARCHAR(2)`
- **Nombres y Email** → `VARCHAR(n)`
- **Descripcion, Notas** → `TEXT`
- **Activo** → `BOOLEAN`
- **FechaIngreso, FechaRegistro** → `DATE`
- **FechaPedido** → `TIMESTAMP`

## Diagrama
Ver `diagrama_er_musa.png`: modelo normalizado con la tabla `CodigosPostales` (3FN).
