<div align="center">

```
   ███████╗ ██████╗ ██╗         ██████╗ ███████╗███████╗██████╗
   ██╔════╝██╔═══██╗██║         ██╔══██╗██╔════╝██╔════╝██╔══██╗
   ███████╗██║   ██║██║         ██║  ██║█████╗  █████╗  ██████╔╝
   ╚════██║██║▄▄ ██║██║         ██║  ██║██╔══╝  ██╔══╝  ██╔═══╝
   ███████║╚██████╔╝███████╗    ██████╔╝███████╗███████╗██║
   ╚══════╝ ╚══▀▀═╝ ╚══════╝    ╚═════╝ ╚══════╝╚══════╝╚═╝
```

### *Dive below `SELECT *` — learn how SQL really thinks.*

[![SQL](https://img.shields.io/badge/Language-SQL-336791?style=for-the-badge&logo=postgresql&logoColor=white)](#)
[![Level](https://img.shields.io/badge/Level-Deep%20Dive-8A2BE2?style=for-the-badge)](#)
[![Status](https://img.shields.io/badge/Status-Learning%20in%20Progress-F7B93E?style=for-the-badge)](#roadmap)
[![License](https://img.shields.io/badge/License-Apache%202.0-2EA44F?style=for-the-badge)](LICENSE)

<sub>A personal lab to learn and practice <b>deep SQL</b>: joins, anti-joins, <code>NULL</code> semantics and the traps nobody warns you about.</sub>

</div>

---

## Table of Contents

<table>
<tr>
<td valign="top" width="50%">

**Getting Started**
- [About the Project](#about-the-project)
- [Repository Map](#repository-map)
- [The Playground Schema](#the-playground-schema)
- [How to Practice](#how-to-practice)

**Lesson 1 · Greatest-per-Group**
- [Max Order per Customer *without* `GROUP BY`](#lesson-1--max-order-per-customer-without-group-by)
  - [Why `GROUP BY` falls short](#why-group-by-falls-short)
  - [Step 1 · Look at the join with no filter](#step-1--look-at-the-join-with-no-filter)
  - [Step 2 · Self-join on `customer_id`](#step-2--self-join-on-customer_id)
  - [Step 3 · Keep the rows with no one bigger](#step-3--keep-the-rows-with-no-one-bigger)
  - [Step 4 · Bring in the customer names](#step-4--bring-in-the-customer-names)

</td>
<td valign="top" width="50%">

**Lesson 2 · Three-Valued Logic**
- [`TRUE`, `FALSE`… and `UNKNOWN`](#lesson-2--three-valued-logic-3vl)
  - [The basic rules of `UNKNOWN`](#the-basic-rules-of-unknown)
  - [Truth tables](#truth-tables)
  - [Traps](#traps)

**Toolbox**
- [Quick habit for debugging any JOIN](#quick-habit-for-debugging-any-join)
- [Cheat Sheet](#cheat-sheet)

**Project**
- [Roadmap](#roadmap)
- [License](#license)

</td>
</tr>
</table>

---

## About the Project

**SQLDeep** is a hands-on notebook for going *beyond the basics* of SQL. Every topic starts with a real query, breaks it apart step by step, and ends with the rule you should remember.

> **Philosophy:** don't memorize the query, understand the rows. If you can predict what each row looks like *before* the `WHERE`, you understand the query.

The original notes inside [`1.sql`](1.sql) are written in **Spanish**; this README is the English guide to them.

---

## Repository Map

```text
SQLDeep/
├── 1.sql                        ← Lesson 1 (anti-join) + Lesson 2 (3VL & NULL traps)
├── query-first-approach.sql     ← scratch queries
│
├── ── Musa: the practice database (online art store) ──────────────────────
├── cvs/                         ← 9 CSVs: countries, categories, products, orders…
├── docker-compose.yml           ← SQL Server 2022 container `musa-sqlserver`
├── diagrama_er_*.png/.svg       ← ER diagrams (logical + SQL Server physical)
├── normalizacion_*.xlsx         ← 1NF → 2NF → 3NF walkthrough
├── apuntes.md                   ← notes: normalization, data types, TiendaLatam → Musa
├── apuntes_sqlserver.md         ← notes: SQL Server in Docker
│
├── ── SQL practice ───────────────────────────────────────────────────────
├── sqlserver/                   ← create + load scripts, and 100 exercises (T-SQL)
│   └── Nivel Básico · 1–20/ … Nivel Muy avanzado · 81–100/
├── postgresql/                  ← same 100 exercises, with PostgreSQL notes
├── ejercicios/                  ← PDFs: 100 exercises + answers
├── revisiones/                  ← reviews of my solutions (hints, not answers)
├── conceptos/                   ← living notes: column functions, CTE ideas
│
├── ── From SQL to .NET ───────────────────────────────────────────────────
├── ruta_estudio_dotnet.md       ← study path: NetMentor courses → Musa API
├── api/
│   ├── README.md                ← build the Musa API step by step (9 phases)
│   ├── docs/decisiones.md       ← architecture decisions (ADR style)
│   ├── docs/arquitectura-celular.md ← how it scales: Alan Kay's cell analogy
│   └── prototipo-celular/       ← runnable modular-monolith prototype (.NET 11)
│
├── README.md                    ← you are here
└── LICENSE                      ← Apache 2.0
```

> 📝 The Musa material (exercises, notes, API guide) is written in **Spanish**.

---

## The Playground Schema

The exercises use two small tables, `Customers` and `Orders` (the same sample data you get in common online SQL editors), plus one extra order added to make things interesting.

```mermaid
erDiagram
    CUSTOMERS ||--o{ ORDERS : places
    CUSTOMERS {
        int customer_id PK
        varchar first_name
        varchar last_name
        int age
        varchar country
    }
    ORDERS {
        int order_id PK
        varchar item
        int amount
        int customer_id FK
    }
```

<details>
<summary><b>Setup script (click to expand)</b></summary>

```sql
CREATE TABLE Customers (
  customer_id INT PRIMARY KEY,
  first_name  VARCHAR(50),
  last_name   VARCHAR(50),
  age         INT,
  country     VARCHAR(10)
);

CREATE TABLE Orders (
  order_id    INT PRIMARY KEY,
  item        VARCHAR(50),
  amount      INT,
  customer_id INT REFERENCES Customers(customer_id)
);

INSERT INTO Customers VALUES
  (1, 'John',   'Doe',       31, 'USA'),
  (2, 'Robert', 'Luna',      22, 'USA'),
  (3, 'David',  'Robinson',  22, 'UK'),
  (4, 'John',   'Reinhardt', 25, 'UK'),
  (5, 'Betty',  'Doe',       28, 'UAE');

INSERT INTO Orders VALUES
  (1, 'Keyboard',   400, 4),
  (2, 'Mouse',      300, 4),
  (3, 'Monitor',  12000, 3),
  (4, 'Keyboard',   400, 1),
  (5, 'Mousepad',   250, 2);

-- The extra order used in Lesson 1
INSERT INTO Orders (order_id, item, amount, customer_id)
VALUES (8, 'Big Mouse', 13500, 3);
```

</details>

---

## How to Practice

1. Open any SQL engine: an online SQL editor, SQLite, PostgreSQL, MySQL or SQL Server.
2. Run the [setup script](#the-playground-schema).
3. Open [`1.sql`](1.sql) and **uncomment one block at a time**.
4. Before running it, **predict the output**. Then run it and compare.

### Practicing with Musa (SQL Server in Docker)
1. Start the database: `docker compose up -d`, then load it with `docker exec musa-sqlserver bash /scripts/cargar.sh` (9 tables, 200 orders).
2. Pick an exercise in [`sqlserver/`](sqlserver/) (or [`postgresql/`](postgresql/)). Each file has the statement; write your solution below it.
3. Check yourself against [`ejercicios/respuestas_tsql_musa.pdf`](ejercicios/) **only after** trying.
4. Ask for a review: hints and verdicts are saved in [`revisiones/`](revisiones/).

---

## Lesson 1 · Max Order per Customer *without* `GROUP BY`

> **Goal:** for each customer, return the **full row** of their most expensive order using an **anti-join** (`LEFT OUTER JOIN` + `IS NULL`).

### Why `GROUP BY` falls short

```sql
SELECT cts.first_name, cts.age, cts.last_name,
       o.item, MAX(o.amount)
FROM Customers cts
INNER JOIN Orders o ON o.customer_id = cts.customer_id
GROUP BY cts.customer_id;
```

`MAX(o.amount)` is correct, but `o.item` is **not** guaranteed to belong to that max row. Strict engines reject the query; permissive ones return an arbitrary item.

### Step 1 · Look at the join with no filter

Always look at the raw joined rows before filtering:

```sql
SELECT
  cts.order_id    AS cts_order_id,
  cts.customer_id AS cts_customer_id,
  cts.amount      AS cts_amount,
  o.order_id      AS o_order_id,
  o.customer_id   AS o_customer_id,
  o.amount        AS o_amount
FROM orders cts
LEFT OUTER JOIN orders o
  ON cts.order_id = o.order_id
 AND o.amount < cts.amount;
```

> **Note:** joining on `order_id` compares each row **only with itself**, so `o.amount < cts.amount` is never true and the right side is always `NULL`. Wrong key, so the next step changes it.

### Step 2 · Self-join on `customer_id`

A `LEFT OUTER JOIN` **returns every row from the left table and only the matching rows from the right table.** Each order `o1` now looks for *bigger* orders `o2` from the **same customer**:

```sql
SELECT
  o1.customer_id AS o1customer_id,
  o1.order_id    AS orden_actual,   -- current order
  o1.amount      AS monto_actual,   -- current amount
  o2.customer_id AS o2customer_id,
  o2.order_id    AS orden_mayor,    -- bigger order
  o2.amount      AS monto_mayor     -- bigger amount
FROM orders o1
LEFT OUTER JOIN orders o2
  ON  o1.customer_id = o2.customer_id
  AND o1.amount < o2.amount
ORDER BY o1.customer_id, o1.order_id, o2.amount;
```

### Step 3 · Keep the rows with no one bigger

If no bigger order exists, `o2` is all `NULL`, which means `o1` **is the max**.

```sql
SELECT o1.*
FROM Orders o1
LEFT OUTER JOIN Orders o2
  ON  o1.customer_id = o2.customer_id
  AND o1.amount < o2.amount
WHERE o2.order_id IS NULL;
```

```mermaid
flowchart LR
    A["Every order o1"] --> B{"Does a bigger o2 exist<br/>for the same customer?"}
    B -- "Yes → o2 has values" --> C["Discarded"]
    B -- "No → o2 is NULL" --> D["Max order"]
```

| customer_id | order_id | item      | amount |
|:-----------:|:--------:|-----------|-------:|
| 1           | 4        | Keyboard  |    400 |
| 2           | 5        | Mousepad  |    250 |
| 3           | 8        | Big Mouse | 13 500 |
| 4           | 1        | Keyboard  |    400 |

> **Ties:** if two orders share the max amount, **both** are returned, because neither one is strictly bigger than the other.


### Step 4 · Bring in the customer names

```sql
SELECT
  cts.first_name,
  cts.last_name,
  o1.order_id,
  o1.item,
  o1.amount
FROM Customers cts
INNER JOIN Orders o1
  ON cts.customer_id = o1.customer_id
LEFT OUTER JOIN Orders o2
  ON  o1.customer_id = o2.customer_id
  AND o1.amount < o2.amount
WHERE o2.order_id IS NULL;
```

---

## Lesson 2 · Three-Valued Logic (3VL)

In SQL, a condition can be **`TRUE`**, **`FALSE`** or **`UNKNOWN`**. `UNKNOWN` appears whenever `NULL` is involved.

> `NULL` means **missing or unknown data**. It is *not* a value and *not* an empty string, so comparing anything to `NULL` with `=` or `<>` yields `UNKNOWN`.

### The basic rules of `UNKNOWN`

| # | Rule | Consequence |
|:-:|------|-------------|
| 1 | **Filters** (`WHERE`, `ON`, `HAVING`) let only `TRUE` through | Rows evaluating to `FALSE` **or** `UNKNOWN` are discarded |
| 2 | **`NOT`** flips `TRUE` ↔ `FALSE`, but `UNKNOWN` stays `UNKNOWN` | `WHERE NOT (col = 5)` does **not** return rows where `col IS NULL` |
| 3 | **`AND` / `OR`** follow the truth tables below | `TRUE OR UNKNOWN` is `TRUE`, since one true side is enough |

### Truth tables

<table>
<tr>
<td>

| `AND` | T | F | U |
|:-----:|:-:|:-:|:-:|
| **T** | T | F | U |
| **F** | F | F | F |
| **U** | U | F | U |

</td>
<td>

| `OR` | T | F | U |
|:----:|:-:|:-:|:-:|
| **T** | T | T | T |
| **F** | T | F | U |
| **U** | T | U | U |

</td>
<td>

| `NOT` | Result |
|:-----:|:------:|
| **T** | F |
| **F** | T |
| **U** | U |

</td>
</tr>
</table>

### Traps

<details open>
<summary><b>Trap 1: <code>= NULL</code> / <code>&lt;&gt; NULL</code></b></summary>

```sql
-- Wrong: never matches anything, the result is always UNKNOWN
SELECT * FROM Orders WHERE customer_id = NULL;

-- Right: use IS NULL / IS NOT NULL
SELECT * FROM Orders WHERE customer_id IS NULL;
```

</details>

<details open>
<summary><b>Trap 2: <code>NOT IN</code> with a <code>NULL</code> in the list</b></summary>

```sql
-- Returns ZERO rows
SELECT * FROM T WHERE id NOT IN (1, 2, NULL);
-- because it expands to:
--   id <> 1 AND id <> 2 AND id <> NULL
--                           └── UNKNOWN ──┘  → the whole AND is never TRUE
```

**Prefer `NOT EXISTS`** whenever the subquery could produce `NULL`s:

```sql
SELECT c.*
FROM Customers c
WHERE NOT EXISTS (
  SELECT 1 FROM Orders o WHERE o.customer_id = c.customer_id
);
```

</details>

<details open>
<summary><b>Trap 3: <code>CHECK</code> constraints accept <code>UNKNOWN</code></b></summary>

A `CHECK` constraint **only rejects rows when the condition is `FALSE`**. `UNKNOWN` passes.

```sql
CREATE TABLE Demo (col INT CHECK (col > 5));

INSERT INTO Demo VALUES (NULL);  -- accepted: NULL > 5 is UNKNOWN, not FALSE
INSERT INTO Demo VALUES (3);     -- rejected: 3 > 5 is FALSE
```

> Need to block `NULL`s too? Add `NOT NULL`.

</details>

> **Filters vs. constraints**
> `WHERE` / `ON` / `HAVING` → *"accept only `TRUE`"*
> `CHECK` → *"reject only `FALSE`"*

---

## Quick Habit for Debugging Any JOIN

> *Section 3 of `1.sql` is still being written.* The habit used throughout Lesson 1:

1. **Remove the `WHERE`** and look at the raw joined rows.
2. **Alias every column** by side (`o1_…`, `o2_…`) so you can tell left from right.
3. **`ORDER BY` the join key** so related rows sit together.
4. **Put the `WHERE` back** and check which rows disappear, and why.

---

## Cheat Sheet

| I want to… | Use | Avoid |
|---|---|---|
| Get the full row of the max per group | `LEFT JOIN … AND a < b WHERE b.id IS NULL` | `GROUP BY` + non-aggregated columns |
| Test for missing data | `IS NULL` / `IS NOT NULL` | `= NULL` / `<> NULL` |
| Exclude rows found in a subquery | `NOT EXISTS` | `NOT IN` (if `NULL`s are possible) |
| Forbid `NULL` in a column | `NOT NULL` | relying on `CHECK` alone |

---

## Roadmap

**SQL**
- [x] Greatest-per-group with anti-join
- [x] Three-valued logic & `NULL` traps
- [x] Musa practice database (SQL Server in Docker + PostgreSQL scripts)
- [x] Column-level functions (`conceptos/README.md`)
- [x] Musa exercises · Nivel Básico 1–20
- [ ] Musa exercises · Nivel Medio 21–40
- [ ] JOIN debugging habit (full write-up)
- [ ] Window functions (`ROW_NUMBER`, `RANK`, `LAG`/`LEAD`) · exercises 41–60
- [ ] CTEs and recursive queries · exercise 81 in progress (`revisiones/`)
- [ ] Indexes and execution plans

**From SQL to .NET** (see [`ruta_estudio_dotnet.md`](ruta_estudio_dotnet.md))
- [x] Study path with NetMentor courses and reference projects
- [x] Musa API plan: 9 phases + architecture decisions
- [x] Cell architecture prototype (modular monolith, .NET 11)
- [x] EF Core + LINQ lab: Northwind project with CRUD over the 9 Musa tables (separate repo)
- [ ] API phase 1 · Categories CRUD
- [ ] API phases 2–9

---

## License

Distributed under the **Apache License 2.0**. See [`LICENSE`](LICENSE) for details.

<div align="center">

---

<sub>Made with coffee, curiosity and a lot of `NULL`s · <b>SQLDeep</b></sub>

*If this helped you understand SQL a little deeper, leave a star!*

</div>
