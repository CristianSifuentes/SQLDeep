# Conceptos SQL · Musa

Documento vivo para ir guardando técnicas que **potencian las consultas**. Cada concepto trae:

- un ejemplo sobre las tablas de **Musa** (tienda online de arte),
- el **resultado real** obtenido en la base de SQL Server,
- las **trampas** más comunes,
- y su **equivalente en PostgreSQL** (el motor del curso).

## Índice
1. [SELECT a nivel campo: funciones sobre columnas](#1-select-a-nivel-campo-funciones-sobre-columnas)
<!-- 2. [Próximo concepto](#2-...) -->

---

## Cómo agregar un concepto
Copia esta plantilla al final del archivo y agrega el enlace en el índice:

````markdown
## N. Nombre del concepto

**Para qué sirve:** una o dos líneas.

```sql
-- Ejemplo sobre las tablas de Musa
SELECT …
FROM …;
```

| Resultado | |
|---|---|
| … | … |

**Trampas:**
- …

**En PostgreSQL:** …
````

---

## 1. SELECT a nivel campo: funciones sobre columnas

**Para qué sirve:** transformar, combinar, convertir o enriquecer cada columna **en el resultado**, sin modificar lo que está guardado en la tabla. Las funciones se pueden anidar: `UPPER(LEFT(p.NombrePais, 3))`.

Todos los ejemplos parten de `SELECT p.NombrePais FROM Paises p`. Los resultados se obtuvieron en la base `Musa`.

### 1.1 Transformar texto
```sql
SELECT p.NombrePais,
       UPPER(p.NombrePais)                          AS Mayus,       -- ARGENTINA
       LOWER(p.NombrePais)                          AS Minus,       -- argentina
       LEFT(p.NombrePais, 3)                        AS Izq3,        -- Arg
       RIGHT(p.NombrePais, 3)                       AS Der3,        -- ina
       SUBSTRING(p.NombrePais, 2, 3)                AS Medio,       -- rge (desde la posición 2, toma 3)
       REVERSE(p.NombrePais)                        AS AlReves,     -- anitnegrA
       REPLACE(p.NombrePais, 'a', '4')              AS Reemplazo,
       TRANSLATE(p.NombrePais, N'áéíóú', N'aeiou')  AS SinTildes,   -- Perú → Peru, México → Mexico
       STUFF(p.NombrePais, 2, 2, '__')              AS Insertar,    -- A__entina (borra 2 desde la 2 e inserta)
       TRIM(p.NombrePais)                           AS SinEspacios,
       REPLICATE('*', LEN(p.NombrePais))            AS Mascara      -- *********
FROM Paises p;
```

### 1.2 Medir y buscar
```sql
SELECT p.NombrePais,
       LEN(p.NombrePais)                    AS Caracteres,    -- Perú → 4
       DATALENGTH(p.NombrePais)             AS Bytes,         -- Perú → 8 (NVARCHAR usa 2 bytes por letra)
       CHARINDEX('a', p.NombrePais)         AS PosicionA,     -- Argentina → 1 (no distingue mayúsculas)
       PATINDEX('%[aeiou]%', p.NombrePais)  AS PrimeraVocal,
       UNICODE(p.NombrePais)                AS CodigoPrimeraLetra  -- A → 65
FROM Paises p;
```

### 1.3 Concatenar
```sql
SELECT CONCAT(p.NombrePais, ' (', p.CodigoPais, ')')               AS ConCodigo,     -- Argentina (AR)
       CONCAT_WS(' · ', p.CodigoPais, p.NombrePais, p.Continente)  AS ConSeparador,  -- AR · Argentina · América del Sur
       p.NombrePais + ' - ' + p.Continente                         AS ConMas,
       QUOTENAME(p.NombrePais)                                     AS EnCorchetes    -- [Argentina]
FROM Paises p;
```

### 1.4 Condicionales
```sql
SELECT p.NombrePais,
       CASE WHEN p.Continente LIKE N'%Sur%'  THEN 'Sudamérica'
            WHEN p.CodigoPais IN ('MX','PA') THEN 'Norte/Centro'
            ELSE 'Otro' END                                       AS Region,
       IIF(LEN(p.NombrePais) > 6, 'Largo', 'Corto')               AS TipoNombre,   -- IIF = CASE corto
       CHOOSE(p.PaisID % 3 + 1, 'Grupo A', 'Grupo B', 'Grupo C')  AS Grupo,        -- elige por posición
       NULLIF(p.NombrePais, N'Argentina')                         AS SinArgentina, -- NULL si son iguales
       COALESCE(NULLIF(p.NombrePais, N'Argentina'), N'(oculto)')  AS Reemplazado   -- primer valor no NULL
FROM Paises p;
```

### 1.5 Convertir tipos
```sql
SELECT CAST(p.NombrePais AS VARCHAR(5))                    AS Recortado,   -- Argentina → Argen
       TRY_CAST(p.NombrePais AS INT)                       AS ANumero,     -- NULL en vez de error
       CAST(p.PaisID AS VARCHAR(3)) + '-' + p.NombrePais   AS IdTexto,     -- 1-Argentina
       FORMAT(p.PaisID, '000')                             AS IdConCeros,  -- 001
       CONVERT(VARCHAR(10), GETDATE(), 103)                AS FechaHoy     -- dd/mm/aaaa (estilo 103)
FROM Paises p;
```
`TRY_CAST` y `TRY_CONVERT` sirven para limpiar datos: si la conversión falla devuelven NULL en lugar de detener la consulta.

### 1.6 Comparar sin importar tildes (COLLATE)
```sql
SELECT NombrePais
FROM Paises
WHERE NombrePais = N'peru' COLLATE Latin1_General_CI_AI;   -- encuentra "Perú"
```
Sin `COLLATE` devuelve 0 filas: la base no distingue mayúsculas (**CI**, case insensitive) pero sí tildes (**AS**, accent sensitive).

### 1.7 Calcular cada fila mirando las demás (funciones de ventana)
```sql
SELECT p.NombrePais,
       ROW_NUMBER() OVER (ORDER BY p.NombrePais)       AS Posicion,
       COUNT(*)     OVER (PARTITION BY p.Continente)   AS PaisesEnSuContinente,
       LAG(p.NombrePais) OVER (ORDER BY p.NombrePais)  AS PaisAnterior
FROM Paises p;
```

### 1.8 Traer datos de otra tabla como columna (subconsulta escalar)
```sql
SELECT p.NombrePais,
       (SELECT COUNT(*) FROM Clientes c   WHERE c.PaisID = p.PaisID) AS Clientes,    -- Argentina → 11
       (SELECT COUNT(*) FROM Sucursales s WHERE s.PaisID = p.PaisID) AS Sucursales
FROM Paises p;
```

### 1.9 Juntar muchas filas en un solo valor
```sql
SELECT STRING_AGG(NombrePais, ', ') WITHIN GROUP (ORDER BY NombrePais) AS Lista
FROM Paises;   -- Argentina, Bolivia, Brasil, …
```

### 1.10 Extras
```sql
SELECT SOUNDEX(p.NombrePais)              AS Fonetico,  -- Argentina → A625 (código de cómo "suena")
       DIFFERENCE(N'Brasil', N'Brazil')   AS Parecido,  -- 4 = suenan casi igual (escala 0 a 4)
       CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', p.NombrePais), 2) AS Huella,
       (SELECT p.NombrePais, p.CodigoPais FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS ComoJson
       -- {"NombrePais":"Argentina","CodigoPais":"AR"}
FROM Paises p;
```

### Trampas
- **`+` con NULL:** `'Argentina' + NULL` da **NULL**. `CONCAT('Argentina', NULL)` da `'Argentina'`. Prefiere `CONCAT` o `CONCAT_WS`.
- **`CAST` a un texto más corto recorta sin avisar:** `CAST('Argentina' AS VARCHAR(5))` → `Argen`.
- **Funciones sobre la columna en el WHERE:** en el SELECT úsalas libremente, pero `WHERE UPPER(NombrePais) = 'PERU'` impide usar índices (ver el ejercicio 97).
- **Alias reservados:** `Coalesce`, `Hash`, `Order`… son palabras reservadas. Usa otro nombre o corchetes: `AS [Hash]`.
- **`LEN` ignora los espacios finales**; `DATALENGTH` cuenta bytes, no caracteres.
- **`COUNT(*) OVER (…)` se calcula después del WHERE:** si filtras filas, la ventana solo ve las que quedaron.

### En PostgreSQL
| SQL Server | PostgreSQL | Nota |
|---|---|---|
| `UPPER`, `LOWER`, `LEFT`, `RIGHT`, `SUBSTRING`, `REVERSE`, `REPLACE`, `TRANSLATE`, `TRIM` | Iguales | |
| `STUFF(s, 2, 2, '__')` | `OVERLAY(s PLACING '__' FROM 2 FOR 2)` | |
| `REPLICATE('*', n)` | `REPEAT('*', n)` | |
| `LEN(s)` | `LENGTH(s)` | `LENGTH` sí cuenta los espacios finales |
| `DATALENGTH(s)` | `OCTET_LENGTH(s)` | En UTF-8, Perú → 5 bytes |
| `CHARINDEX('a', s)` | `POSITION('a' IN s)` o `STRPOS(s, 'a')` | Distingue mayúsculas: Argentina → 9 |
| `PATINDEX('%[aeiou]%', s)` | `REGEXP_INSTR(s, '[aeiou]')` | PostgreSQL 15+ |
| `UNICODE(s)` | `ASCII(s)` | Devuelve el código de la primera letra |
| `a + b` | `a \|\| b` | También da NULL si uno es NULL |
| `CONCAT`, `CONCAT_WS` | Iguales | Ignoran los NULL |
| `QUOTENAME(s)` | `QUOTE_IDENT(s)` o `FORMAT('%I', s)` | |
| `CASE`, `NULLIF`, `COALESCE` | Iguales | |
| `IIF(c, a, b)` | `CASE WHEN c THEN a ELSE b END` | `IIF` no existe |
| `CHOOSE(i, 'A', 'B', 'C')` | `(ARRAY['A','B','C'])[i]` | |
| `CAST(x AS tipo)` | `CAST(x AS tipo)` o `x::tipo` | |
| `TRY_CAST` | No existe | Valida antes con una expresión regular: `CASE WHEN s ~ '^\d+$' THEN s::int END` |
| `FORMAT(n, '000')` | `LPAD(n::text, 3, '0')` o `TO_CHAR(n, 'FM000')` | |
| `CONVERT(VARCHAR(10), GETDATE(), 103)` | `TO_CHAR(CURRENT_DATE, 'DD/MM/YYYY')` | |
| `COLLATE Latin1_General_CI_AI` | `unaccent(s) ILIKE unaccent('peru')` | Extensión `unaccent` |
| `ROW_NUMBER`, `LAG`, `COUNT(*) OVER` | Iguales | |
| `STRING_AGG(s, ', ') WITHIN GROUP (ORDER BY s)` | `STRING_AGG(s, ', ' ORDER BY s)` | |
| `SOUNDEX`, `DIFFERENCE` | `soundex`, `difference` | Extensión `fuzzystrmatch` |
| `HASHBYTES('SHA2_256', s)` | `ENCODE(SHA256(CONVERT_TO(s, 'UTF8')), 'hex')` | |
| `FOR JSON PATH` | `JSON_BUILD_OBJECT('NombrePais', s, …)` | |
