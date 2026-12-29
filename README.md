<div align="center">

```
   ███████╗ ██████╗ ██╗         ██████╗ ███████╗███████╗██████╗
   ██╔════╝██╔═══██╗██║         ██╔══██╗██╔════╝██╔════╝██╔══██╗
   ███████╗██║   ██║██║         ██║  ██║█████╗  █████╗  ██████╔╝
   ╚════██║██║▄▄ ██║██║         ██║  ██║██╔══╝  ██╔══╝  ██╔═══╝
   ███████║╚██████╔╝███████╗    ██████╔╝███████╗███████╗██║
   ╚══════╝ ╚══▀▀═╝ ╚══════╝    ╚═════╝ ╚══════╝╚══════╝╚═╝
```

### *Dive below `SELECT *`: learn how SQL really thinks.*

[![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](#quick-start)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-scripts-336791?style=for-the-badge&logo=postgresql&logoColor=white)](postgresql/)
[![License](https://img.shields.io/badge/License-Apache%202.0-2EA44F?style=for-the-badge)](LICENSE)

<sub>A personal lab to learn and practice <b>deep SQL</b>, from <b>three-valued logic</b> to recursive CTEs, RFM and concurrency, on one small, realistic database: <b>Musa</b>, an online art store.</sub>

</div>

---

## Table of Contents

<table>
<tr>
<td valign="top" width="33%">

**Orientation**
- [At a glance](#at-a-glance)
- [How the pieces fit](#how-the-pieces-fit)
- [Repository map](#repository-map)
- [Quick start](#quick-start)

**Part I · Musa database**
- [Domain](#the-domain)
- [Schema in four layers](#schema-in-four-layers)
- [Design decisions in the schema](#design-decisions-in-the-schema)
- [Load pipeline](#load-pipeline)
- [Known data quirks](#known-data-quirks)

</td>
<td valign="top" width="33%">

**Part II · SQL curriculum**
- [100 exercises in 5 levels](#100-exercises-in-5-levels)
- [Supporting material](#supporting-material)
- [T-SQL vs PostgreSQL](#t-sql-vs-postgresql)

**Part III · SQL deep dives**
- [Lesson 1 · Greatest-per-group](#lesson-1--max-order-per-customer-without-group-by)
- [Lesson 2 · Three-valued logic](#lesson-2--three-valued-logic-3vl)
- [Debugging any JOIN](#quick-habit-for-debugging-any-join)
- [Cheat sheet](#cheat-sheet)

**More**
- [Companion repositories](#beyond-sql--companion-repositories)

</td>
<td valign="top" width="34%">

**Project**
- [Branches and history](#branches-and-history)
- [Conventions](#conventions-and-safety-rules)
- [Roadmap](#roadmap) · [License](#license)

</td>
</tr>
</table>

---

## At a glance

| | |
|---|---|
| **Database** | Musa: 9 tables in 4 layers, **1,020 rows** (12 countries, 8 categories, 4 customer types, 20 branches, 40 employees, 100 customers, 39 products, 200 orders, 597 order lines) |
| **SQL curriculum** | **100 exercises** in 5 levels, for **T-SQL** and **PostgreSQL**, with integrator exercises, paper worksheets, PDF answers and written reviews |
| **SQL deep dives** | Anti-join greatest-per-group, three-valued logic, `NULL` traps, a JOIN-debugging habit |
| **Companion repos** | [MusaCelular](https://github.com/CristianSifuentes/MusaCelular) solves the 100 exercises in C# and checks them against this T-SQL; [MusaEvolutivo](https://github.com/CristianSifuentes/MusaEvolutivo) grows Musa into a distributed .NET demo |
| **Language** | This README is in English; notes and exercises are in **Spanish** |

---

## How the pieces fit

```mermaid
flowchart LR
    subgraph DATA["Part I · Data"]
        CSV["cvs/ · 9 CSV files"] --> LOAD["sqlserver/cargar.sh<br/>BULK INSERT"]
        LOAD --> DB[("musa-sqlserver<br/>SQL Server 2022 · Musa")]
        CSV --> PG[("PostgreSQL<br/>postgresql/02_cargar_csv.sql")]
    end
    subgraph SQL["Parts II–III · SQL"]
        EX["100 exercises<br/>sqlserver/ · postgresql/"]
        DEEP["1.sql · deep dives"]
        REV["revisiones/ · conceptos/"]
    end
    subgraph NET["Companion repositories"]
        CELL["MusaCelular<br/>100 exercises in C# · Dynabook"]
        DEMO["MusaEvolutivo<br/>42 scenes · 3 brokers"]
    end
    DB --> EX
    DB --> CELL
    DB -. "read-only" .-> DEMO
    EX -- "same 100 exercises,<br/>checked row by row" --> CELL
```

The path is deliberate: **understand the rows** (predict them before running the query), **own the model** (schema and constraints), then **practice on real questions** (100 exercises, five levels). Translating the SQL to .NET happens in the [companion repositories](#beyond-sql--companion-repositories).

---

## Repository map

```text
SQLDeep/
├── 1.sql                           ← deep dives: anti-join (Lesson 1) and 3VL/NULL traps (Lesson 2)
├── query-first-approach.sql        ← scratch queries
├── solid-principle-metalmap.sql    ← scratch: SOLID mental map
│
├── ── Musa: the practice database ───────────────────────────────────────────────
├── docker-compose.yml              ← SQL Server 2022 container `musa-sqlserver` (password from .env)
├── cvs/                            ← 9 CSVs, numbered in dependency order (01_Paises … 09_DetallePedidos)
├── diagrama_er_musa*.png/.svg      ← logical ER diagram and its "map" version
├── diagrama_er_sqlserver.png/.svg  ← physical ER diagram (SQL Server)
├── normalizacion_*.xlsx            ← 1NF → 2NF → 3NF walkthrough
├── apuntes.md                      ← notes: normalization, PostgreSQL types, TiendaLatam → Musa
├── apuntes_sqlserver.md            ← notes: SQL Server types, conversions, error behavior
│
├── ── SQL practice ──────────────────────────────────────────────────────────────
├── sqlserver/
│   ├── 01_crear_tablas.sql         ← DDL (4 layers, PK/FK/UNIQUE/CHECK)
│   ├── 02_cargar_csv.sql           ← BULK INSERT of the 9 CSVs
│   ├── cargar.sh                   ← runs inside the container: CSV → UTF-16LE → sqlcmd
│   ├── ejemplo_integrador_01-40.sql
│   └── Nivel Básico · 1–20/ … Nivel Muy avanzado · 81–100/   ← 100 exercises + integrators
├── postgresql/                     ← the same 100 exercises + 01_crear_tablas / 02_cargar_csv / 03 (pgAdmin)
├── ejercicios/                     ← PDFs: statements, answers, paper worksheets per level
├── revisiones/                     ← written reviews of my solutions (hints, not answers)
└── conceptos/                      ← living notes: column functions, CTE ideas
```

---

## Quick start

### Prerequisites
| Tool | Why |
|---|---|
| Docker Desktop | SQL Server 2022 (`linux/amd64`, runs under Rosetta on Apple Silicon) |
| `sqlcmd`, Azure Data Studio, DBeaver or VS Code | to run the exercises |

### 1 · Database
```bash
echo 'MSSQL_SA_PASSWORD=<a strong password>' > .env       # never committed
docker compose up -d
docker exec musa-sqlserver bash /scripts/cargar.sh        # creates the 9 tables and loads the CSVs
```
Check the load (expected 12 · 8 · 4 · 20 · 40 · 100 · 39 · 200 · 597):
```sql
SELECT 'Paises' AS Tabla, COUNT(*) AS Filas FROM Paises
UNION ALL SELECT 'Categorias', COUNT(*) FROM Categorias
UNION ALL SELECT 'TiposCliente', COUNT(*) FROM TiposCliente
UNION ALL SELECT 'Sucursales', COUNT(*) FROM Sucursales
UNION ALL SELECT 'Empleados', COUNT(*) FROM Empleados
UNION ALL SELECT 'Clientes', COUNT(*) FROM Clientes
UNION ALL SELECT 'Productos', COUNT(*) FROM Productos
UNION ALL SELECT 'Pedidos', COUNT(*) FROM Pedidos
UNION ALL SELECT 'DetallePedidos', COUNT(*) FROM DetallePedidos;
```
PostgreSQL instead: run `postgresql/01_crear_tablas.sql`, then `postgresql/02_cargar_csv.sql` (or `03_crear_tablas_pgadmin.sql` from pgAdmin).

### Environment
| Variable | Used by | Meaning |
|---|---|---|
| `MSSQL_SA_PASSWORD` | `docker-compose.yml` (from `.env`) | SA password of `musa-sqlserver`. Never committed |

---

# Part I · The Musa database

## The domain

Musa is an **online art store selling in 12 countries** (11 in South America plus Panama): painting, sculpture, photography, ceramics, printmaking, illustrations, art books and art supplies. Branches sell in person (an employee serves a customer at a branch), and customers are typed as **Regular, Premium, Corporativo or VIP**. It started as the "TiendaLatam" class exercise; [`apuntes.md`](apuntes.md) keeps the ID-by-ID equivalence.

## Schema in four layers

The DDL in [`sqlserver/01_crear_tablas.sql`](sqlserver/01_crear_tablas.sql) creates the tables **in dependency order**: each layer only references the layers above it.

| Layer | Tables | Rows | Role |
|---|---|---:|---|
| 1 · Catalogs | `Paises`, `Categorias`, `TiposCliente` | 12 · 8 · 4 | Reference data, no foreign keys |
| 2 · Operation | `Sucursales`, `Empleados`, `Clientes`, `Productos` | 20 · 40 · 100 · 39 | Who sells, who buys, what is sold |
| 3 · Sales | `Pedidos` | 200 | The order header |
| 4 · N:M | `DetallePedidos` | 597 | Order lines: order × product |

```mermaid
erDiagram
    Paises ||--o{ Sucursales : "has"
    Paises ||--o{ Clientes : "lives in"
    Sucursales ||--o{ Empleados : "employs"
    TiposCliente ||--o{ Clientes : "classifies"
    Categorias ||--o{ Productos : "groups"
    Clientes ||--o{ Pedidos : "places"
    Sucursales ||--o{ Pedidos : "sells"
    Empleados ||--o{ Pedidos : "serves"
    Pedidos ||--|{ DetallePedidos : "contains"
    Productos ||--o{ DetallePedidos : "appears in"

    Paises {
        int PaisID PK
        char CodigoPais UK "CHAR(2)"
        nvarchar NombrePais
        nvarchar Continente
    }
    Categorias {
        int CategoriaID PK
        nvarchar NombreCategoria
        nvarchar Descripcion "NULL"
    }
    TiposCliente {
        int TipoClienteID PK
        nvarchar NombreTipo
        nvarchar Descripcion "NULL"
    }
    Sucursales {
        int SucursalID PK
        nvarchar NombreSucursal
        nvarchar Ciudad
        int PaisID FK
        nvarchar DireccionCompleta
        bit Activo
    }
    Empleados {
        int EmpleadoID PK
        nvarchar Nombre
        nvarchar Apellido
        nvarchar Email UK
        int SucursalID FK
        date FechaIngreso
        nvarchar Cargo
        bit Activo
    }
    Clientes {
        int ClienteID PK
        nvarchar Nombre
        nvarchar Apellido
        nvarchar Email UK
        varchar Telefono "NULL"
        int PaisID FK
        nvarchar Ciudad
        int TipoClienteID FK
        date FechaRegistro
        bit Activo
    }
    Productos {
        int ProductoID PK
        varchar CodigoProducto UK
        nvarchar NombreProducto
        int CategoriaID FK
        decimal Precio "DECIMAL(10,2) CHECK >= 0"
        int Stock "CHECK >= 0"
        nvarchar Descripcion "NULL"
        bit Activo
    }
    Pedidos {
        int PedidoID PK
        int ClienteID FK
        int SucursalID FK
        int EmpleadoID FK
        datetime2 FechaPedido
        nvarchar Estado
        decimal Total "DECIMAL(12,2)"
        nvarchar Notas "NULL"
    }
    DetallePedidos {
        int DetalleID PK
        int PedidoID FK
        int ProductoID FK
        int Cantidad "CHECK > 0"
        decimal PrecioUnitario "price at sale time"
    }
```

Rendered diagrams: [`diagrama_er_musa.svg`](diagrama_er_musa.svg) (logical), [`diagrama_er_musa_mapa.svg`](diagrama_er_musa_mapa.svg) (map) and [`diagrama_er_sqlserver.svg`](diagrama_er_sqlserver.svg) (physical).

## Design decisions in the schema

| Decision | Where | Why it matters |
|---|---|---|
| **Price snapshot** | `DetallePedidos.PrecioUnitario` vs `Productos.Precio` | The product price is *today's*; the line keeps the price *at the moment of sale*, so history does not change when the catalog does (exercise 39 measures the gap) |
| One line per product per order | `UQ_Detalle_Pedido_Producto (PedidoID, ProductoID)` | Quantities are summed, never duplicated. MusaEvolutivo's scene 14 shows why this blocks variants (A4 and A3 in one order) |
| Domain rules as constraints | `CHECK (Precio >= 0)`, `CHECK (Stock >= 0)`, `CHECK (Cantidad > 0)` | The database rejects impossible states. A `CHECK` only rejects `FALSE`, never `UNKNOWN` ([Lesson 2](#lesson-2--three-valued-logic-3vl)), hence `NOT NULL` as well |
| Natural keys kept unique | `CodigoPais`, `CodigoProducto`, `Email` | Surrogate `IDENTITY` keys for joins, natural keys for business identity |
| Unicode text, exact money | `NVARCHAR` for names, `DECIMAL(10,2)` / `DECIMAL(12,2)` | Accents in Spanish names; no binary floating point for money |
| Optional data is explicit | only `Telefono`, `Notas`, `Descripcion` accept `NULL` | Every `NULL` is a design choice, so `IS NULL` questions (exercise 12) mean something |
| Soft state | `Activo BIT DEFAULT 1` | Deactivate instead of deleting rows that history references |
| Normalized to 3NF | `normalizacion_*.xlsx` | From one flat sheet to the 9 tables |

## Load pipeline

```mermaid
flowchart LR
    A["cvs/*.csv<br/>UTF-8 with BOM, CRLF"] -->|"sed: strip BOM and CR"| B["UTF-8, LF"]
    B -->|"iconv → UTF-16LE<br/>+ FF FE BOM"| C["/tmp/csv16/*.csv"]
    C -->|"sqlcmd 01_crear_tablas.sql"| D["9 empty tables"]
    D -->|"sqlcmd 02_cargar_csv.sql<br/>BULK INSERT widechar"| E[("Musa · 1,020 rows")]
```

`BULK INSERT` on Linux only reads accented text correctly as **UTF-16LE with a BOM**, which is why [`cargar.sh`](sqlserver/cargar.sh) converts the files inside the container. `/csv` and `/scripts` are mounted **read-only**; the data lives in the `mssql-data` volume.

## Known data quirks

They are kept on purpose: [MusaEvolutivo](https://github.com/CristianSifuentes/MusaEvolutivo) treats them as questions for the client, never as `if`s.

| Quirk | Where it shows up |
|---|---|
| An "original", signed oil painting ("Óleo Atardecer en los Andes") has **stock 399** | Original or print? MusaEvolutivo scene 14 (variants) |
| Variants hidden in product names ("A4", "50x70", "x20") | MusaEvolutivo scene 14 |
| **Seven names appear with two `EmpleadoID`s** and two roles | MusaEvolutivo scene 13: trees are built by ID, never by name |
| "Santiago" exists in Chile and in Panama | MusaEvolutivo scene 12: mapping by (country, city) |
| No self-referencing FK: there is no hierarchy yet | [`conceptos/ideas_cte.md`](conceptos/ideas_cte.md), MusaEvolutivo scene 13 (`Empleados.JefeID` proposal) |
| Orders served by an employee of another branch | Exercise 89 (data quality) |

---

# Part II · SQL curriculum

## 100 exercises in 5 levels

Each exercise is one file with the business question at the top; the solution goes below it. Each level closes with an **integrator** (one long query combining the level), a step-by-step guide (`*_paso_a_paso.md`) and, in some levels, a manual or "mental" version solved on paper first.

| Level | Range | Concepts |
|---|---|---|
| **Básico** | 1–20 | `SELECT`, `WHERE`, `LIKE`, `BETWEEN`, `IN`, `IS NULL`, `DISTINCT`, `ORDER BY`, aggregates, string and date functions |
| **Medio** | 21–40 | `INNER`/`LEFT` joins, anti-joins, `GROUP BY` / `HAVING`, `CASE`, subqueries, date bucketing |
| **Avanzado** | 41–60 | Window functions (`RANK`, `DENSE_RANK`, `NTILE`, `LAG`, running totals, moving averages), set operators, pivots, `ROLLUP` / `GROUPING SETS`, `STRING_AGG` |
| **Experto** | 61–80 | Views, scalar and table functions, procedures with optional and output parameters, temp tables and table variables, control flow, transactions, `TRY…CATCH`, triggers, auditing, `OUTPUT`, `MERGE`, safe dynamic SQL, indexes |
| **Muy avanzado** | 81–100 | Recursive CTEs, gaps and islands, RFM, cohorts, market basket, Pareto, median, anomalies, dynamic pivot, year over year, concurrency without overselling, offset vs keyset paging, sargability, JSON, temporal tables, a final monthly report |

<details>
<summary><b>Básico · 1–20</b></summary>

`001` catálogo de países · `002` productos caros · `003` poco stock · `004` clientes registrados en 2024 · `005` pedidos cancelados · `006` apellidos con R · `007` buscar por palabra · `008` pedidos de un cliente entre fechas · `009` ciudades de los clientes · `010` vendedores · `011` rango de precios · `012` pedidos sin notas · `013` tamaño de la base · `014` estadísticas de precios · `015` nombre completo · `016` valor del inventario · `017` pedidos de diciembre 2024 · `018` pedidos grandes completados · `019` sucursales fuera de Argentina · `020` antigüedad de los empleados
</details>

<details>
<summary><b>Medio · 21–40</b></summary>

`021` pedidos con nombres · `022` productos y su categoría · `023` quién atendió a un cliente · `024` compras fuera de una sucursal · `025` pedidos por estado · `026` ventas por sucursal · `027` ventas por país · `028` clientes frecuentes · `029` clientes sin pedidos · `030` productos más vendidos · `031` ventas por categoría · `032` pedidos por mes · `033` clasificar productos por precio · `034` por encima del promedio · `035` detalle de un pedido · `036` clientes que compran en el extranjero · `037` pedidos atendidos por empleado · `038` ticket promedio por tipo de cliente · `039` precio cobrado vs precio actual · `040` del registro a la primera compra
</details>

<details>
<summary><b>Avanzado · 41–60</b></summary>

`041` sucursales sobre el promedio · `042` el pedido más caro de cada cliente · `043` top 3 por categoría · `044` ventas acumuladas 2024 · `045` crecimiento mes a mes · `046` frecuencia de compra · `047` promedio móvil de 3 meses · `048` participación por categoría · `049` cuartiles de clientes · `050` compradores de pintura · `051` pintura sí, libros no · `052` vendidos en ambos años · `053` clientes que dejaron de comprar · `054` directorio de contactos · `055` matriz categoría × año · `056` pedidos por sucursal y estado · `057` subtotales por país y sucursal · `058` varios agrupamientos en uno · `059` top 2 productos por sucursal · `060` productos de cada pedido en una línea
</details>

<details>
<summary><b>Experto · 61–80</b></summary>

`061` vista de ventas · `062` función escalar: total del cliente · `063` función de tabla: pedidos entre fechas · `064` procedimiento con parámetro opcional · `065` parámetros de salida · `066` tabla temporal para segmentar · `067` variable de tabla · `068` IF/ELSE con variables · `069` WHILE: calendario de meses · `070` transacción: registrar un pedido · `071` TRY…CATCH · `072` procedimiento transaccional robusto · `073` trigger: descontar stock · `074` auditoría de precios · `075` UPDATE con OUTPUT · `076` MERGE desde una tabla de staging · `077` recalcular totales · `078` borrado seguro de cancelados · `079` SQL dinámico seguro · `080` índices para una consulta frecuente
</details>

<details>
<summary><b>Muy avanzado · 81–100</b></summary>

`081` calendario con CTE recursiva · `082` rachas de compra (gaps & islands) · `083` segmentación RFM · `084` análisis de cohortes · `085` productos que se compran juntos · `086` regla de Pareto · `087` mediana vs promedio · `088` detección de anomalías · `089` calidad de datos: empleado de otra sucursal · `090` pivot dinámico · `091` más vendido por país con empates · `092` primer y último producto de cada cliente · `093` comparación interanual · `094` clientes perdidos de alto valor · `095` reserva de stock sin sobreventa · `096` paginación offset vs keyset · `097` reescribir consultas no sargables · `098` JSON de entrada y salida · `099` tabla temporal versionada · `100` proyecto final: reporte mensual
</details>

## Supporting material

| Folder / file | Content |
|---|---|
| [`ejercicios/`](ejercicios/) | `ejercicios_tsql_musa.pdf` (statements), `respuestas_tsql_musa.pdf` (answers: open **only after** trying), `hoja_papel_nivel_*.pdf` (paper worksheets for 21–100) |
| [`revisiones/`](revisiones/) | Written reviews of my solutions: what is right, what to check, hints and a checklist, **never the answer** (e.g. exercise 81, recursive calendar) |
| [`conceptos/README.md`](conceptos/README.md) | Living reference of column-level SQL: text, search, concatenation, `CASE`, conversions, `COLLATE` for accent-insensitive search, windows, scalar subqueries, `STRING_AGG`, traps and PostgreSQL equivalents |
| [`conceptos/ideas_cte.md`](conceptos/ideas_cte.md) | CTE ideas on Musa: plain CTEs, recursive CTEs that fit the current model, and those that need a hierarchy |
| [`sqlserver/ejemplo_integrador_01-40.sql`](sqlserver/ejemplo_integrador_01-40.sql) | A worked integrator over levels 1–40 |
| [`apuntes_sqlserver.md`](apuntes_sqlserver.md) · [`apuntes.md`](apuntes.md) | Normalization, data types per engine, conversions and error behavior |

**Practice loop:** read the question → predict the rows → write the query → compare with the PDF → ask for a review → record it in `revisiones/`. The same exercise then runs in C# in [MusaCelular](https://github.com/CristianSifuentes/MusaCelular)'s Dynabook, checked row by row against the official T-SQL.

## T-SQL vs PostgreSQL

| Topic | SQL Server | PostgreSQL |
|---|---|---|
| Auto-increment | `INT IDENTITY(1,1)` | `INT GENERATED ALWAYS AS IDENTITY` / `SERIAL` |
| Unicode text | `NVARCHAR(n)` | `VARCHAR(n)` (always Unicode) |
| Booleans | `BIT` | `BOOLEAN` |
| Top-N | `TOP (n)` / `OFFSET … FETCH` | `LIMIT n` / `OFFSET … FETCH` |
| Accent-insensitive search | `COLLATE Latin1_General_CI_AI` | `unaccent()` |
| String aggregation | `STRING_AGG(x, ', ') WITHIN GROUP (ORDER BY …)` | `STRING_AGG(x, ', ' ORDER BY …)` |
| Median | `PERCENTILE_CONT(0.5) WITHIN GROUP (…) OVER (…)` (window) | `PERCENTILE_CONT(0.5) WITHIN GROUP (…)` (aggregate) |
| Pivot | `PIVOT` | `crosstab()` or `FILTER (WHERE …)` |
| Bulk load | `BULK INSERT` (UTF-16LE on Linux) | `COPY … FROM` |
| Error handling | `TRY…CATCH`, `THROW` | `EXCEPTION` blocks in PL/pgSQL |

---

# Part III · SQL deep dives

The notes live in [`1.sql`](1.sql) (in Spanish). They use two small tables, `Customers` and `Orders` (the sample data of common online SQL editors), plus one extra order.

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

How to practice: run the setup, open `1.sql`, **uncomment one block at a time**, and **predict the output before running it**.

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

> Joining on `order_id` compares each row **only with itself**, so `o.amount < cts.amount` is never true and the right side is always `NULL`. Wrong key, so the next step changes it.

### Step 2 · Self-join on `customer_id`

A `LEFT OUTER JOIN` returns every row from the left table and only the matching rows from the right. Each order `o1` now looks for *bigger* orders `o2` from the **same customer**:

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

> **Ties:** if two orders share the max amount, **both** are returned, because neither is strictly bigger. On Musa, exercise 42 asks the same question and exercise 91 makes ties explicit.

### Step 4 · Bring in the customer names

```sql
SELECT cts.first_name, cts.last_name, o1.order_id, o1.item, o1.amount
FROM Customers cts
INNER JOIN Orders o1
  ON cts.customer_id = o1.customer_id
LEFT OUTER JOIN Orders o2
  ON  o1.customer_id = o2.customer_id
  AND o1.amount < o2.amount
WHERE o2.order_id IS NULL;
```

### Four ways to the same answer

| Technique | Ties | Cost profile | Portable |
|---|---|---|---|
| Anti-join (`LEFT JOIN … IS NULL`) | returns all | quadratic per group without an index on `(customer_id, amount)` | everywhere |
| `NOT EXISTS (bigger order)` | returns all | usually the same plan as the anti-join | everywhere |
| `ROW_NUMBER() OVER (PARTITION BY … ORDER BY amount DESC) = 1` | picks one (add a tiebreaker) | one sort per partition | engines with window functions |
| `RANK() … = 1` | returns all | one sort per partition | engines with window functions |

## Lesson 2 · Three-Valued Logic (3VL)

In SQL a condition can be **`TRUE`**, **`FALSE`** or **`UNKNOWN`**. `UNKNOWN` appears whenever `NULL` is involved. `NULL` means **missing or unknown data**: it is not a value and not an empty string, so comparing anything to `NULL` with `=` or `<>` yields `UNKNOWN`.

| # | Rule | Consequence |
|:-:|------|-------------|
| 1 | **Filters** (`WHERE`, `ON`, `HAVING`) let only `TRUE` through | Rows evaluating to `FALSE` **or** `UNKNOWN` are discarded |
| 2 | **`NOT`** flips `TRUE` ↔ `FALSE`, but `UNKNOWN` stays `UNKNOWN` | `WHERE NOT (col = 5)` does **not** return rows where `col IS NULL` |
| 3 | **`AND` / `OR`** follow the truth tables below | `TRUE OR UNKNOWN` is `TRUE`: one true side is enough |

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

<details open>
<summary><b>Trap 1: <code>= NULL</code> / <code>&lt;&gt; NULL</code></b></summary>

```sql
SELECT * FROM Orders WHERE customer_id = NULL;   -- never matches: always UNKNOWN
SELECT * FROM Orders WHERE customer_id IS NULL;  -- right
```
</details>

<details open>
<summary><b>Trap 2: <code>NOT IN</code> with a <code>NULL</code> in the list</b></summary>

```sql
SELECT * FROM T WHERE id NOT IN (1, 2, NULL);   -- ZERO rows
--   id <> 1 AND id <> 2 AND id <> NULL
--                           └── UNKNOWN ──┘  → the whole AND is never TRUE

SELECT c.* FROM Customers c                       -- prefer NOT EXISTS
WHERE NOT EXISTS (SELECT 1 FROM Orders o WHERE o.customer_id = c.customer_id);
```
</details>

<details open>
<summary><b>Trap 3: <code>CHECK</code> constraints accept <code>UNKNOWN</code></b></summary>

```sql
CREATE TABLE Demo (col INT CHECK (col > 5));
INSERT INTO Demo VALUES (NULL);  -- accepted: NULL > 5 is UNKNOWN, not FALSE
INSERT INTO Demo VALUES (3);     -- rejected: 3 > 5 is FALSE
```
Need to block `NULL`s too? Add `NOT NULL`. That is why every money and quantity column in Musa is `NOT NULL` *and* has a `CHECK`.
</details>

> **Filters vs. constraints:** `WHERE` / `ON` / `HAVING` accept only `TRUE`; `CHECK` rejects only `FALSE`.

More places where 3VL bites: `COUNT(col)` skips `NULL`s while `COUNT(*)` does not; `AVG` ignores `NULL`s, so it is not `SUM / COUNT(*)`; `GROUP BY` and `DISTINCT` put all `NULL`s in one group; a `UNIQUE` constraint in SQL Server allows a single `NULL`, while PostgreSQL allows many.

## Quick habit for debugging any JOIN

1. **Remove the `WHERE`** and look at the raw joined rows.
2. **Alias every column** by side (`o1_…`, `o2_…`) so you can tell left from right.
3. **`ORDER BY` the join key** so related rows sit together.
4. **Put the `WHERE` back** and check which rows disappear, and why.
5. **Count before and after** each join: a count that grows means a fan-out (1:N); one that shrinks means an `INNER JOIN` is dropping rows. MusaEvolutivo's scene 21 shows online orders vanishing from a report exactly this way.

## Cheat sheet

| I want to… | Use | Avoid |
|---|---|---|
| Get the full row of the max per group | anti-join, `NOT EXISTS`, or `ROW_NUMBER()` with a tiebreaker | `GROUP BY` + non-aggregated columns |
| Test for missing data | `IS NULL` / `IS NOT NULL` | `= NULL` / `<> NULL` |
| Exclude rows found in a subquery | `NOT EXISTS` | `NOT IN` (if `NULL`s are possible) |
| Forbid `NULL` in a column | `NOT NULL` | relying on `CHECK` alone |
| Keep a filter index-friendly | `col >= @d AND col < DATEADD(day, 1, @d)` | `YEAR(col) = …`, functions on the column (exercise 97) |
| Page large results | keyset: `WHERE id > @last ORDER BY id` | a deep `OFFSET` (exercise 96) |
| Make a `TOP` deterministic | a unique tiebreaker in `ORDER BY` | `TOP` / `NTILE` over ties (exercises 40, 83) |
| Reserve the last unit safely | `UPDATE … SET Stock = Stock - @n WHERE Stock >= @n`, then check `@@ROWCOUNT` | read, then write (exercise 95) |

---

# Beyond SQL · companion repositories

SQLDeep is only about SQL. The .NET work that grew out of these exercises lives in its own repositories:

| Repository | What it is | How it uses SQLDeep |
|---|---|---|
| [**MusaCelular**](https://github.com/CristianSifuentes/MusaCelular) | .NET 11 modular monolith, "Kay between cells, Clean inside": 6 cells, a generic CRUD ribosome, a saga with compensation, a web desktop and the **Dynabook**, 211 tests. It was born here as `api/prototipo-celular` and moved out with its history | Runs on the `musa-sqlserver` database from this repo and solves the **100 exercises in C#**, comparing every result row by row with the official T-SQL |
| [**MusaEvolutivo**](https://github.com/CristianSifuentes/MusaEvolutivo) | .NET 10 console demo told as a story: 42 scenes from OOP to outbox/inbox, dead letters, versioned contracts, RabbitMQ, Azure Service Bus, Amazon SQS and tracing (it used to live here as `api/demo-consola`) | Uses real Musa rows, read-only from this database |
| [**MusaParticulas**](https://github.com/CristianSifuentes/MusaParticulas) | MusaEvolutivo split into atomic commits with a PDF guide per part | — |

The data quirks above are not cleaned on purpose: MusaEvolutivo treats them as questions for the client (scenes 12–14 and 21), and MusaCelular's immune system turns constraint violations into clear HTTP errors.

---

## Branches and history

Git flow: `features/*` → `develop` → `main`. On 2026-12-28 the .NET code moved out: `api/prototipo-celular` and its docs went to [MusaCelular](https://github.com/CristianSifuentes/MusaCelular) (with their history), and `api/demo-consola` was removed because [MusaEvolutivo](https://github.com/CristianSifuentes/MusaEvolutivo) already holds the same code. The older `features/*` branches below still contain that code as it was.

| Branch group | Content | State |
|---|---|---|
| `features/UNKNOWN`, `relevant-info`, `advanced-sql` | 3VL notes, first CTEs, advanced SQL | merged (`UNKNOWN` keeps 2 extra commits) |
| `features/architecture-step-1`, `LinqConsultas` | The cell organism, now in MusaCelular | merged, then moved out |
| `features/PhilosophyI` … `Philosophy21`, `Broker*`, `Observabilidad`, `MapaMental`, `Pendientes` | Demo scenes 12–42, now in MusaEvolutivo | merged, then moved out |
| `features/cell-biology` | Practice: the 2024 branch report (`sqlserver/practice.sql`) | local, 2 commits ahead |

## Conventions and safety rules

- **Secrets never live in the repo:** `MSSQL_SA_PASSWORD` comes from `.env`. Never print the password, not even in logs.
- **Answers are opened last:** try the exercise, then check `respuestas_tsql_musa.pdf`; reviews in `revisiones/` give hints, never the answer.
- **The data is not cleaned:** its quirks are part of the practice.
- **Notes in Spanish**, explaining the *why*.

---

## Roadmap

- [x] Greatest-per-group with an anti-join · three-valued logic and `NULL` traps
- [x] Musa database (SQL Server in Docker + PostgreSQL scripts), 100 exercises in both dialects
- [x] Column-level functions and CTE ideas (`conceptos/`)
- [x] Personal practice · Nivel Básico 1–20
- [ ] Personal practice · Nivel Medio 21–40 (in progress)
- [ ] Practice: 2024 branch report for South and Central America (`sqlserver/practice.sql`)
- [ ] Window functions by hand · 41–60
- [ ] Recursive CTEs · exercise 81 (first review in `revisiones/`)
- [ ] Indexes and execution plans

---

## License

Distributed under the **Apache License 2.0**. See [`LICENSE`](LICENSE).

<div align="center">

---

<sub>Made with coffee, curiosity and a lot of <code>NULL</code>s · <b>SQLDeep</b></sub>

*If this helped you understand SQL a little deeper, leave a star!*

</div>
