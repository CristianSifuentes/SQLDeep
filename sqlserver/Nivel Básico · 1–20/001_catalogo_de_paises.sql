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
-- select p.NombrePais from Paises p 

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


