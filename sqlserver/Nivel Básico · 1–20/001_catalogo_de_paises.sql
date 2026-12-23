/* ========================================================================
   Ejercicio 1 · Nivel Básico · Catálogo de países
   ========================================================================

   Enunciado:
     Lista el nombre y el código de todos los países, ordenados
     alfabéticamente por nombre.

   Conceptos: SELECT · ORDER BY

   Respuesta (T-SQL): ejercicios/respuestas_tsql_musa.pdf, ejercicio 1
   ======================================================================== */
USE Musa;
GO

-- Escribe tu solución aquí:
-- select * from Paises order by NombrePais;
-- select * from paises order by Continente;
-- select * from paises where CodigoPais = 'PA';
 select p.NombrePais, p.CodigoPais from Paises p 
  ORDER BY p.NombrePais;

-- transformar texto
select 
p.NombrePais,
UPPER(p.NombrePais) as Mayus,-- Chile -> Chile
LOWER(p.NombrePais) as Minus,-- Chile -> chile
LEFT(p.NombrePais, 3) as izq3, -- Chile -> Chi
RIGHT(p.NombrePais, 3) as Dear3, -- Chile -> ile
SUBSTRING(p.NombrePais, 2, 3) as Medio, -- hil (desde la posicion 2, tema 3)
REVERSE(p.NombrePais) as AlReves, -- Chile -> elihc
REPLACE(p.NombrePais, 'a', 'b') as Reemplazo, -- Chile -> Chile (no hay a ni b), pero en el caso de Aregentina -> brgentinb
TRANSLATE(p.NombrePais, N'áéíóú', N'aeiou') as SinTildes, -- Perú -> Peru
STUFF(p.NombrePais, 2, 2, '__') as Insertar, --
TRIM(p.NombrePais) as SinEspacios, --> no se puede probar porque todos los paises ninguno tiene espacio
REPLICATE('*', LEN(p.NombrePais)) --> Perú -> ***
 from paises p

-- medir y buscar 
 select 
 p.NombrePais,
 LEN(p.NombrePais) as Caracteres, -- Perú -> 4
 DATALENGTH(p.NombrePais) as Bytes, -- Perú - 8 (NVARCHAR usa 2 bytes por letra),
 CHARINDEX('a', p.NombrePais)

  from paises p


/* ========================================================================
   REVISIÓN DE LO QUE LLEVAS (tu código de arriba no se tocó)
   ========================================================================
   Todo ejecuta bien. Detalles para corregir:

   1. UPPER: el comentario dice "Chile -> Chile"; el resultado es CHILE.
   2. Alias "Dear3": seguramente querías "Der3" (derecha).
   3. SUBSTRING: "tema 3" -> "toma 3". Chile -> hil.
   4. REPLACE('a','b'): bien visto. Argentina -> brgentinb: también cambia la
      "A" mayúscula, porque la base NO distingue mayúsculas (collation CI).
      Ojo con el typo "Aregentina". Chile no cambia porque no tiene "a".
   5. STUFF(p.NombrePais, 2, 2, '__'): falta el comentario.
      Chile -> C__le (borra 2 letras desde la posición 2 y pone "__").
   6. TRIM: correcto, ningún país tiene espacios. Pruébalo así:
      SELECT '[' + TRIM('  Chile  ') + ']';   -- [Chile]
   7. REPLICATE: "Perú -> ***" son 4 asteriscos (****), porque Perú tiene 4
      letras. Además le falta alias: la columna sale "(No column name)".
      Agrégale  AS Mascara.
   8. CHARINDEX('a', ...) también sin alias. Resultados:
      Argentina -> 1 (encuentra la "A"), Chile -> 0 (no existe = 0, no NULL).
   9. Costumbre: termina cada consulta con ";" para separarlas.
   ======================================================================== */


/* ========================================================================
   CONSULTAS DE REFERENCIA (comentadas)
   Del README: conceptos/README.md, sección 1 "SELECT a nivel campo".
   Para probar una: selecciona las líneas, quita los "--" (Cmd + /) y ejecuta.
   Los resultados son los reales de la base Musa.
   ======================================================================== */

-- ---------- 1.2 Medir y buscar (completo) ----------
-- SELECT p.NombrePais,
--        LEN(p.NombrePais)                    AS Caracteres,         -- Perú -> 4
--        DATALENGTH(p.NombrePais)             AS Bytes,              -- Perú -> 8 (NVARCHAR = 2 bytes por letra)
--        CHARINDEX('a', p.NombrePais)         AS PosicionA,          -- Argentina -> 1, Chile -> 0
--        PATINDEX('%[aeiou]%', p.NombrePais)  AS PrimeraVocal,       -- Chile -> 3, Ecuador -> 1
--        UNICODE(p.NombrePais)                AS CodigoPrimeraLetra  -- Chile -> 67 ("C")
-- FROM Paises p;

-- ---------- 1.3 Concatenar ----------
-- SELECT CONCAT(p.NombrePais, ' (', p.CodigoPais, ')')               AS ConCodigo,     -- Chile (CL)
--        CONCAT_WS(' · ', p.CodigoPais, p.NombrePais, p.Continente)  AS ConSeparador,  -- CL · Chile · América del Sur
--        p.NombrePais + ' - ' + p.Continente                         AS ConMas,        -- Chile - América del Sur
--        QUOTENAME(p.NombrePais)                                     AS EnCorchetes    -- [Chile]
-- FROM Paises p;
--
-- Trampa: con "+" un NULL anula todo. CONCAT lo ignora:
-- SELECT 'Chile' + NULL AS ConMas, CONCAT('Chile', NULL) AS ConConcat;   -- NULL | Chile

-- ---------- 1.4 Condicionales ----------
-- SELECT p.NombrePais,
--        CASE WHEN p.Continente LIKE N'%Sur%'  THEN 'Sudamérica'
--             WHEN p.CodigoPais IN ('MX','PA') THEN 'Norte/Centro'
--             ELSE 'Otro' END                                       AS Region,       -- Chile -> Sudamérica, México -> Norte/Centro
--        IIF(LEN(p.NombrePais) > 6, 'Largo', 'Corto')               AS TipoNombre,   -- Chile -> Corto, Argentina -> Largo
--        CHOOSE(p.PaisID % 3 + 1, 'Grupo A', 'Grupo B', 'Grupo C')  AS Grupo,        -- Chile (ID 2) -> 2 % 3 + 1 = 3 -> Grupo C
--        NULLIF(p.NombrePais, N'Argentina')                         AS SinArgentina, -- Argentina -> NULL
--        COALESCE(NULLIF(p.NombrePais, N'Argentina'), N'(oculto)')  AS Reemplazado   -- Argentina -> (oculto)
-- FROM Paises p;

-- ---------- 1.5 Convertir tipos ----------
-- SELECT CAST(p.NombrePais AS VARCHAR(5))                    AS Recortado,   -- Argentina -> Argen (recorta sin avisar)
--        TRY_CAST(p.NombrePais AS INT)                       AS ANumero,     -- NULL en vez de error
--        CAST(p.PaisID AS VARCHAR(3)) + '-' + p.NombrePais   AS IdTexto,     -- 2-Chile
--        FORMAT(p.PaisID, '000')                             AS IdConCeros,  -- 002
--        CONVERT(VARCHAR(10), GETDATE(), 103)                AS FechaHoy     -- dd/mm/aaaa
-- FROM Paises p;
--
-- Compara: CAST da error, TRY_CAST da NULL
-- SELECT CAST('Chile' AS INT);       -- Error: Conversion failed
-- SELECT TRY_CAST('Chile' AS INT);   -- NULL

-- ---------- 1.6 Comparar sin importar tildes (COLLATE) ----------
-- SELECT NombrePais FROM Paises WHERE NombrePais = N'peru';                                -- 0 filas
-- SELECT NombrePais FROM Paises WHERE NombrePais = N'peru' COLLATE Latin1_General_CI_AI;   -- Perú

-- ---------- 1.7 Funciones de ventana ----------
-- SELECT p.NombrePais,
--        ROW_NUMBER() OVER (ORDER BY p.NombrePais)       AS Posicion,              -- Chile -> 4
--        COUNT(*)     OVER (PARTITION BY p.Continente)   AS PaisesEnSuContinente,  -- Chile -> 10 (América del Sur)
--        LAG(p.NombrePais) OVER (ORDER BY p.NombrePais)  AS PaisAnterior           -- Chile -> Brasil
-- FROM Paises p;
-- Ojo: si agregas WHERE, la ventana solo ve las filas filtradas y los números cambian.

-- ---------- 1.8 Subconsulta escalar (datos de otra tabla como columna) ----------
-- SELECT p.NombrePais,
--        (SELECT COUNT(*) FROM Clientes c   WHERE c.PaisID = p.PaisID) AS Clientes,    -- Chile -> 10, Argentina -> 11
--        (SELECT COUNT(*) FROM Sucursales s WHERE s.PaisID = p.PaisID) AS Sucursales   -- Chile -> 2,  Argentina -> 3
-- FROM Paises p;

-- ---------- 1.9 Juntar muchas filas en un solo valor ----------
-- SELECT STRING_AGG(NombrePais, ', ') WITHIN GROUP (ORDER BY NombrePais) AS Lista
-- FROM Paises;   -- Argentina, Bolivia, Brasil, Chile, Colombia, Ecuador, México, Panamá, …

-- ---------- 1.10 Extras ----------
-- SELECT SOUNDEX(p.NombrePais)              AS Fonetico,  -- Chile -> C400
--        DIFFERENCE(N'Brasil', N'Brazil')   AS Parecido,  -- 4 = suenan casi igual (0 a 4)
--        CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', p.NombrePais), 2) AS Huella,
--        (SELECT p.NombrePais, p.CodigoPais FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS ComoJson
--        -- {"NombrePais":"Chile","CodigoPais":"CL"}
-- FROM Paises p;


