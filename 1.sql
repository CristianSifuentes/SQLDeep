-- Online SQL Editor to Run SQL Online.
-- Use the editor to create new tables, insert data and all other SQL operations.
  
 -- SELECT cts.first_name, cts.age, cts.last_name,  
 --  o.item, o.amount

-- FROM Customers cts inner join orders o on
-- o.customer_id = cts.customer_id;

--1. Obtener el máximo por compra sin GROUP BY (Anti-Join con LEFT OUTER JOIN)
--insert into Orders (order_id, item, amount, customer_id)
--values(8, 'Big Mouse', 13500, 3);

--select * from orders;




 -- SELECT cts.first_name, cts.age, cts.last_name,  
  -- o.item, max(o.amount)

-- FROM Customers cts inner join orders o on
-- o.customer_id = cts.customer_id
-- group by cts.customer_id;

 -- SELECT 
 -- cts.first_name,
 -- cts.last_name, 
 -- o.order_id, 
 -- o.amount

  -- from Customers cts 
-- left outer join orders o 
--on cts.customer_id = o.customer_id 
-- where o.customer_id is not null;


 /*SELECT 

*
  from orders cts 
left outer join orders o 
on cts.order_id = o.order_id and o.amount < cts.amount
where o.order_id is null;*/

/*SELECT
  o1.*
FROM Orders o1
LEFT OUTER JOIN Orders o2
  ON o1.customer_id = o2.customer_id
 AND o1.amount < o2.amount
WHERE o2.order_id IS NULL;*/


/*SELECT
  cts.first_name,
  cts.last_name,
  o1.order_id,
  o1.item,
  o1.amount
FROM Customers cts
INNER JOIN Orders o1
  ON cts.customer_id = o1.customer_id
LEFT OUTER JOIN Orders o2
  ON o1.customer_id = o2.customer_id
 AND o1.amount < o2.amount
WHERE o2.order_id IS NULL;*/


-- 1. Ver el LEFT OUTER JOIN sin filtro (WHERE)
/*SELECT
  cts.order_id  AS cts_order_id,
  cts.customer_id AS cts_customer_id,
  cts.amount    AS cts_amount,
  o.order_id    AS o_order_id,
  o.customer_id AS o_customer_id,
  o.amount      AS o_amount
FROM orders cts
LEFT OUTER JOIN orders o
  ON cts.order_id = o.order_id
 AND o.amount < cts.amount;*/
 -- 2. Ver la diferencia al unir por customer_id (sin WHERE todavía)
 -- devuelve todas las filas de la tabla izquierda y solo las filas coincidentes de la tabla derecha. 
select * from orders;
 SELECT
  o1.customer_id as o1customer_id,
  o1.order_id AS orden_actual,
  o1.amount   AS monto_actual,
  o2.customer_id as o2customer_id,
  o2.order_id AS orden_mayor,
  o2.amount   AS monto_mayor
FROM orders o1
LEFT OUTER JOIN orders o2
  ON o1.customer_id = o2.customer_id
  AND o1.amount < o2.amount
WHERE o2.order_id IS NULL;
--ORDER BY o1.customer_id, o1.order_id, o2.amount;


-- 3. Hábito rápido para depurar cualquier JOIN en SQL


---------------------------

-- , la lógica trivalente (3VL) significa que una expresión lógica o condición no solo puede ser TRUE o FALSE, sino también UNKNOWN cuando interviene NULL. NULL representa un dato faltante o desconocido, no un valor ni una cadena vacía, por lo que comparar algo contra NULL con = o <> produce UNKNOWN.


-- reglas basica de UNKNOWN
-- 1 Filtros (where, on, having) solo permiten pasar TRUE,
 -- por lo que si la condición es UNKNOWN o FALSE, la fila se descarta.
-- 2 NOT: Invierte TRUE y FALSE, pero UNKNOWN sigue 
-- siendo UNKNOWN. Por eso WHERE NOT (Columna = 5) no devuelve 
-- filas donde Columna es null. 
-- 3  AND: True and Unknown = Unknown, 
-- False and Unknown = False, 
-- Unknown and Unknown = Unknown
-- OR: True or Unknown = True (porque basta con que una de las condiciones sea verdadera),
-- False or Unknown = Unknown,
-- Unknown or Unknown = Unknown



-- Trampas

-- * Comparar con = o <> NULL no funciona como se espera. 
-- Siempre devuelve UNKNOWN, por lo que la fila se descarta. 
-- Para comprobar si un valor es NULL, hay que usar IS NULL o IS NOT NULL.

-- * NOT IN con un NULL:
-- Si la lista de NOT IN contiene al menos un NULL
-- (por ejemplo  WHERE Id NOT IN (1, 2, NULL)), la condición completa devuelve UNKNOWN para todas las filas,
-- por lo que no se devuelve ninguna fila.
-- id <> 1 and id <> 2 and id <> NULL es equivalente a id NOT IN (1, 2, NULL) y también devuelve UNKNOWN para todas las filas.
-- suele ser mejor usar NOT EXISTS en lugar de NOT IN cuando hay posibilidad de NULLs.

-- * Restricciones CHECK: Una restriccion CHECK solo rechaza filas cuando 
-- la condicion es FALSE. Si la condición es UNKNOWN, la fila se acepta. Por ejemplo, si tenemos CHECK (Columna > 5), una fila con Columna = NULL no se rechaza, porque NULL > 5 es UNKNOWN, no FALSE.


/*select 'hi' as welcome;
-- no necesita dividirse entre decimales
select 1500 as numero_entero;
-- convierte un valor de un tipo de dato a otro
select cast(1500 as numeric(10,2)) as numero_decimal;
-- 4 decimales, incluyendo la ,
select cast(1500455636.67789 as numeric(12,2)) as numero_decimal;
--psql:commands.sql:8: ERROR:  numeric field overflow
--DETAIL:  A field with precision 10, scale 2 must round to an absolute value less than 10^8.
select 'tipo_dato_texto' as tipo_dato;
select 
cast('tipo_de_dato_text' as varchar(16)) as tipo_dato2;
select true as bolean_true;
select false as bolean_false;

select current_date as fecha_hoy;
select '2024-07-31'::DATE 
AS FECHA;

select '2024-07-31'::TIMESTAMP 
AS TIMESTAMP_ejemplo;

SELECT NOW() AS MOMENTO_ACTUAL;*/

