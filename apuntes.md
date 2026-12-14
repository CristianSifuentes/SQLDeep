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

## Equivalencias TiendaLatam → Musa
Los PDF del curso de Platzi siguen hablando de "Tienda Latam" y de sus productos. Esta tabla sirve para traducirlos a Musa. **Los IDs, precios, stock, clientes, pedidos y sucursales son los mismos**; solo cambian los nombres.

### Proyecto
| En los PDF del curso | En Musa |
|---|---|
| Tienda Latam / TiendaLatam | **Musa**, tienda online de arte |
| `CREATE DATABASE tienda_latam;` / `tiendalatam` | `CREATE DATABASE musa;` (PostgreSQL) · base `Musa` (SQL Server) |
| Carpeta `TiendaLatam_CSV` | `Musa_CSV` (copia de trabajo en `SQLDeep/cvs`) |
| Contenedor `tiendalatam-sqlserver` | `musa-sqlserver` |
| Correos de empleados `@tiendalatam.com` | `@musa.art` |
| Sucursal física donde el cliente "paga en caja" | Musa vende en línea: las sucursales funcionan como galerías o puntos de retiro |

### Categorías (mismo `CategoriaID`)
| ID | TiendaLatam | Musa | Prefijo del código |
|---|---|---|---|
| 1 | Electrónica | Pintura | `ELEC-` → `PINT-` |
| 2 | Ropa y Calzado | Escultura | `ROPA-` → `ESC-` |
| 3 | Hogar y Decoración | Fotografía | `HOGAR-` → `FOTO-` |
| 4 | Alimentación | Materiales de Arte | `ALIM-` → `MAT-` |
| 5 | Deportes y Outdoors | Cerámica | `DEP-` → `CER-` |
| 6 | Libros y Educación | Libros de Arte | `LIBRO-` → `LIB-` |
| 7 | Belleza y Cuidado Personal | Grabado y Serigrafía | `BELL-` → `GRAB-` |
| 8 | Juguetes y Entretenimiento | Ilustración y Láminas | `JUG-` → `ILUS-` |

### Productos (mismo `ProductoID`, precio y stock)
| ID | TiendaLatam | Musa |
|---|---|---|
| 1 | Laptop HP ProBook 450 | Óleo Atardecer en los Andes |
| 2 | Monitor Dell 24 FHD | Acuarela Puerto de Valparaíso |
| 3 | Smartphone Samsung A55 | Acrílico Ritmo Urbano |
| 4 | Teclado Logitech MX Keys | Acuarela Colibrí |
| 5 | Mouse Inalámbrico MX Master | Carboncillo Estudio de Manos |
| 6 | Auriculares Sony WH-1000XM5 | Óleo Bodegón con Granadas |
| 7 | Tablet iPad Air 10.9 | Tríptico Mar del Plata |
| 8 | Disco SSD Externo 1TB | Pastel Mercado de Otavalo |
| 9 | Zapatillas Nike Air Max | Bronce Pequeño Cóndor |
| 10 | Remera Polo Ralph Lauren | Máscara Diablada Tallada |
| 11 | Jean Levi 511 Slim | Resina Bailarina |
| 12 | Campera The North Face | Piedra Pachamama |
| 13 | Vestido Zara Floral | Alambre Tango |
| 14 | Botas Timberland Classic | Hierro Torso |
| 15 | Sillón Relax 3 Cuerpos | Fotografía Salar de Uyuni |
| 16 | Set Sábanas Percal 400h | Fotografía Calles de Cartagena |
| 17 | Cafetera Nespresso Vertuo | Fotografía Patagonia Nocturna |
| 18 | Aspiradora Dyson V15 | Fotografía Machu Picchu al Alba |
| 19 | Lámpara de Pie LED | Fotografía Valparaíso en Color |
| 20 | Aceite de Oliva Extra Virgen 1L | Set de Pinceles Pelo de Marta |
| 21 | Café Origen Etiopía 250g | Óleos Profesionales 6 Colores |
| 22 | Té Verde Matcha 100g | Bloc de Acuarela 300 g A4 |
| 23 | Chocolates Lindt Selección | Lienzo con Bastidor 50x70 |
| 24 | Bicicleta MTB Specialized | Vasija Ceremonial de Gres |
| 25 | Pelota Fútbol Adidas Pro | Taza Raku Esmaltada |
| 26 | Raqueta Tenis Wilson Blade | Jarrón Azul Talavera |
| 27 | Colchoneta Yoga 6mm | Cuenco Pintado a Mano |
| 28 | Mancuernas 10kg Par | Set de Platos de Barro Negro |
| 29 | Clean Code - Robert Martin | La Historia del Arte - Gombrich |
| 30 | El Principito - Saint-Exupéry | El Diario de Frida Kahlo |
| 31 | Sapiens - Yuval Harari | Modos de Ver - John Berger |
| 32 | Python para Análisis de Datos | Botero - Obra Completa |
| 33 | Perfume Chanel N°5 50ml | Xilografía Selva |
| 34 | Crema Hidratante Nivea Q10 | Serigrafía Ojo de Dios |
| 35 | Set Maquillaje MAC Studio | Litografía Ciudad Vertical |
| 36 | LEGO City Police Station | Ilustración Ciudad Neón |
| 37 | Muñeca Barbie Astronauta | Lámina Flora Andina |
| 38 | Hot Wheels 20 autos Pack | Postales Ilustradas x20 |
| 39 | Juego de Mesa Catan | Lámina Mapa Mítico de América |

### Ejemplos de los PDF
| PDF | Ejemplo original | Cómo leerlo en Musa |
|---|---|---|
| Conoce TiendaLatam | María entra a una sucursal en Bogotá y compra un smartphone y café | María compra en línea un óleo y un set de pinceles |
| Entidades y atributos | El smartphone costaba $299 y hoy $349 (por eso existe `PrecioUnitario`) | La acuarela costaba $299 y hoy $349: la idea es la misma |
| Tipos de relaciones | Un smartphone y café en el mismo pedido (N:M) | Un óleo y un lienzo en el mismo pedido |
| Normalización | Laptop HP y Mouse Logitech en la tabla plana | Óleo Atardecer en los Andes y Carboncillo Estudio de Manos (así está en el Excel `normalizacion_*.xlsx`) |
| Tipos de datos | `'Laptop HP ProBook 450'` como ejemplo de TEXT | `'Óleo Atardecer en los Andes'` |
| INSERT | `INSERT INTO categorias (nombre) VALUES ('Electrónica')` | `VALUES ('Pintura')` |
| SELECT / UPDATE | Laptop Dell, Mouse Logitech, Teclado, Monitor | Óleo, Set de Pinceles, Acuarela Colibrí, Fotografía Salar de Uyuni (así están en los scripts) |

### Nombres de tablas y columnas en PostgreSQL
Los scripts del curso no usan siempre los mismos nombres. En Musa se usan los de `postgresql/03_crear_tablas_pgadmin.sql`, que coinciden con los CSV:

| En los PDF y scripts del curso | En Musa |
|---|---|
| `tipo_cliente`, `tipos_clientes`, `Tipo_cliente` | `tipos_cliente` |
| `detalles_pedidos` | `detalle_pedidos` |
| `nombre` (país) | `nombre_pais` |
| `nombre` (categoría) | `nombre_categoria` |
| `nombre` (producto) | `nombre_producto` |
| `nombre` (sucursal) | `nombre_sucursal` |
| `nombre_cliente` | `nombre` + `apellido` |
| `correo` | `email` |
| `fecha` | `fecha_pedido` (TIMESTAMP: guarda también la hora) |
| `precio_unit` | `precio_unitario` |
| `codigo` (`'CHL'`, 3 letras) | `codigo_pais` (`'CL'`, 2 letras) |
