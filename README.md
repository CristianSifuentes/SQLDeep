<div align="center">

```
   ███████╗ ██████╗ ██╗         ██████╗ ███████╗███████╗██████╗
   ██╔════╝██╔═══██╗██║         ██╔══██╗██╔════╝██╔════╝██╔══██╗
   ███████╗██║   ██║██║         ██║  ██║█████╗  █████╗  ██████╔╝
   ╚════██║██║▄▄ ██║██║         ██║  ██║██╔══╝  ██╔══╝  ██╔═══╝
   ███████║╚██████╔╝███████╗    ██████╔╝███████╗███████╗██║
   ╚══════╝ ╚══▀▀═╝ ╚══════╝    ╚═════╝ ╚══════╝╚══════╝╚═╝
```

### *Dive below `SELECT *`: learn how SQL really thinks, then make .NET speak it.*

[![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](#quick-start)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-scripts-336791?style=for-the-badge&logo=postgresql&logoColor=white)](postgresql/)
[![.NET](https://img.shields.io/badge/.NET-10%20%7C%2011-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](#part-v--the-cell-organism-prototipo-celular)
[![EF Core](https://img.shields.io/badge/EF%20Core-10-6A3FB5?style=for-the-badge)](#read-strategies-traducida--híbrida--nativa)
[![Brokers](https://img.shields.io/badge/Brokers-RabbitMQ%20%7C%20Service%20Bus%20%7C%20SQS-FF6600?style=for-the-badge&logo=rabbitmq&logoColor=white)](#transports-one-contract-four-brokers)
[![Tests](https://img.shields.io/badge/Tests-450%2B-2EA44F?style=for-the-badge)](#testing-strategy)
[![License](https://img.shields.io/badge/License-Apache%202.0-2EA44F?style=for-the-badge)](LICENSE)

<sub>A personal lab that goes from <b>three-valued logic</b> to a <b>distributed, observable .NET system</b>, all on one small, realistic database: <b>Musa</b>, an online art store.</sub>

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

**Part IV · From SQL to .NET**
- [Study path](#study-path)
- [Decisions D1–D13](#architecture-decisions-d1d13)

</td>
<td valign="top" width="34%">

**Part V · Cell organism**
- [Kay outside, Clean inside](#kay-outside-clean-inside)
- [Cells and building blocks](#cells-and-building-blocks)
- [The six laws](#the-six-laws-of-the-organism)
- [Read strategies](#read-strategies-traducida--híbrida--nativa)
- [Saga: buying a work](#saga-buying-a-work)
- [Endpoint catalog](#endpoint-catalog)
- [Advanced C# map](#advanced-c-map)

**Part VI · Console demo**
- [42 scenes in four arcs](#42-scenes-in-four-arcs)
- [Messaging guarantees](#messaging-guarantees)
- [Transports](#transports-one-contract-four-brokers)
- [Decisions, risks, fitness functions](#decisions-risks-and-fitness-functions)

**Project**
- [Testing strategy](#testing-strategy) · [Tech stack](#tech-stack)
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
| **Solution 1 · `api/prototipo-celular`** | .NET 11 modular monolith: **6 cells**, 4 building blocks, a web desktop, the **100 exercises solved in C#** and compared row by row with the official T-SQL, **211 tests** |
| **Solution 2 · `api/demo-consola`** | .NET 10 console demo: **42 scenes** from OOP to outbox/inbox, dead letters, versioned contracts, a second process, **RabbitMQ, Azure Service Bus and Amazon SQS**, and W3C tracing; **246 test methods** |
| **Architecture records** | 13 API decisions (D1–D13), 40+ demo decisions (DC1–DC46), a risk register (R1–R21), fitness functions, an AsyncAPI 3.0 contract |
| **Language** | This README is in English; notes, exercises, code comments and the `api/` docs are in **Spanish** |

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
    subgraph NET["Parts IV–VI · .NET"]
        GUIDE["api/README.md<br/>9-phase guide + D1–D13"]
        CELL["api/prototipo-celular<br/>6 cells · Dynabook"]
        DEMO["api/demo-consola<br/>42 scenes · 3 brokers"]
    end
    DB --> EX
    DB --> CELL
    DB -. "read-only" .-> DEMO
    EX -- "same 100 exercises,<br/>solved in LINQ" --> CELL
    GUIDE --> CELL
    CELL -- "ideas that grew<br/>into distribution" --> DEMO
```

The path is deliberate: **understand the rows** (SQL), **own the model** (schema and constraints), **translate it** (EF Core and LINQ, checked against the SQL), then **distribute it** without losing correctness (messages, idempotency, observability).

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
├── conceptos/                      ← living notes: column functions, CTE ideas
│
├── ── From SQL to .NET ──────────────────────────────────────────────────────────
├── ruta_estudio_dotnet.md          ← study path: NetMentor courses → Musa API
└── api/
    ├── README.md                   ← build the Musa API by hand, 9 phases
    ├── docs/decisiones.md          ← D1–D13 (ADR style)
    ├── docs/arquitectura-celular.md← Alan Kay's cell analogy + Clean Architecture
    ├── prototipo-celular/          ← .NET 11 modular monolith (MusaCelular.slnx)
    │   ├── src/BuildingBlocks/     ← SharedKernel · Messaging · Persistencia · Ribosoma
    │   ├── src/Modules/            ← Organizacion · Clientes · Catalogo · Ventas · Notificaciones · Consultas
    │   ├── src/Musa.Api/           ← composition root, endpoints, wwwroot/index.html (desktop)
    │   └── tests/                  ← Musa.Consultas.Tests · Musa.Organismo.Tests
    └── demo-consola/               ← .NET 10 console demo (MusaDemo.slnx)
        ├── ARCHITECTURE.md         ← purpose, glossary, DC decisions, risks, fitness functions
        ├── docs/                   ← evolucion.md · mapa-mental.md · asyncapi.yaml
        ├── src/Musa.Demo/          ← 42 scenes: Dominio · Aplicacion · Mensajeria · Puertos · Datos · Salida …
        ├── src/Musa.Contratos/     ← the shared contract (hormones, Dinero, recorded payloads)
        ├── src/Musa.Plataforma*/   ← transports: in-memory, RabbitMQ, Service Bus, SQS; traces
        ├── src/Musa.Notificaciones/← a receiver in its own process (Generic Host)
        └── tests/                  ← unit + integration (Testcontainers)
```

---

## Quick start

### Prerequisites
| Tool | Why |
|---|---|
| Docker Desktop | SQL Server 2022 (`linux/amd64`, runs under Rosetta on Apple Silicon) and the brokers |
| .NET SDK 11 (plus the .NET 10 runtime) | `prototipo-celular` targets `net11.0`; `demo-consola` targets `net10.0` |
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

### 2 · The cell organism
```bash
cd api/prototipo-celular
export MUSA_CONN="Server=localhost,1433;Database=Musa;User Id=sa;Password=<password>;TrustServerCertificate=True"
dotnet run --project src/Musa.Api      # http://localhost:5162/ desktop · /swagger
dotnet test                            # tests that need the database are skipped without MUSA_CONN
```

### 3 · The console demo
```bash
cd api/demo-consola
dotnet run --project src/Musa.Demo                 # interactive menu
dotnet run --project src/Musa.Demo -- --todas      # all 42 scenes
dotnet run --project src/Musa.Demo -- --escena 27  # one scene
dotnet test                                        # broker tests need Docker; skipped without it
```

### Environment variables
| Variable | Used by | Meaning |
|---|---|---|
| `MSSQL_SA_PASSWORD` | `docker-compose.yml` (from `.env`) | SA password of `musa-sqlserver` |
| `MUSA_CONN` | both solutions | Connection string. Optional: without it the prototype uses in-memory adapters and the demo uses in-memory rows |
| `MUSA_BUS` | demo | `amqp://…` switches the in-memory bus to RabbitMQ |
| `MUSA_RECEPTORES_REMOTOS` | demo | Receivers that live in another process (e.g. `Notificaciones`) |
| `MUSA_SERVICEBUS` | demo | Azure Service Bus connection string (or `dotnet user-secrets`) |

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
| One line per product per order | `UQ_Detalle_Pedido_Producto (PedidoID, ProductoID)` | Quantities are summed, never duplicated. Demo scene 14 shows why this blocks variants (A4 and A3 in one order) |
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

They are kept on purpose: the demo treats them as questions for the client, never as `if`s.

| Quirk | Where it shows up |
|---|---|
| An "original", signed oil painting ("Óleo Atardecer en los Andes") has **stock 399** | Original or print? Demo scene 14 (variants), risk R9 |
| Variants hidden in product names ("A4", "50x70", "x20") | Demo scene 14 |
| **Seven names appear with two `EmpleadoID`s** and two roles | Demo scene 13: trees are built by ID, never by name |
| "Santiago" exists in Chile and in Panama | Demo scene 12: mapping by (country, city) |
| No self-referencing FK: there is no hierarchy yet | [`conceptos/ideas_cte.md`](conceptos/ideas_cte.md), demo scene 13 (`Empleados.JefeID` proposal) |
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

**Practice loop:** read the question → predict the rows → write the query → compare with the PDF → ask for a review → record it in `revisiones/`. The same exercise then runs in C# inside the [Dynabook](#kay-outside-clean-inside), checked row by row against the official T-SQL.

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
5. **Count before and after** each join: a count that grows means a fan-out (1:N); one that shrinks means an `INNER JOIN` is dropping rows. Demo scene 21 shows online orders vanishing from a report exactly this way.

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

# Part IV · From SQL to .NET

## Study path

[`ruta_estudio_dotnet.md`](ruta_estudio_dotnet.md) orders the NetMentor courses (basic, intermediate and advanced programming, **EF Core**, Web API, architectures) against Musa: which exercise becomes which endpoint, the reference projects on disk, and an EF Core + LINQ lab on Northwind.

[`api/README.md`](api/README.md) is the build-it-by-hand guide in **9 phases**:

| Phase | Builds | Main idea |
|---|---|---|
| 1 | Catálogo cell: Categories CRUD | Solution layout, 4 projects, EF Core mapped to the existing database, connection string without secrets in code |
| 2 | Products | Relationships, filters, pagination |
| 3 | One use case = one command or query | CQS without a framework |
| 4 | Errors as values + ProblemDetails | `Result` and its HTTP mapping |
| 5 | Rich domain | `Producto` with its own rules |
| 6 | Orders | Musa becomes multicellular |
| 7 | Reports | Raw SQL where SQL is better |
| 8 | Tests | Unit, integration, architecture |
| 9 | Security and operation | Authentication, configuration, observability |

## Architecture decisions D1–D13

From [`api/docs/decisiones.md`](api/docs/decisiones.md):

| # | Decision |
|---|---|
| D1 | Clean Architecture, adopted **gradually** |
| D2 | Repository vs `DbContext` used directly |
| D3 | Service class, handlers or MediatR |
| D4 | Errors are communicated as values (`Result`) |
| D5 | Controllers, not Minimal APIs (for the guided API) |
| D6 | The database rules: no migrations at the start |
| D7 | Shared configuration and centralized versions |
| D8 | Raw SQL or Dapper for reports *(proposal)* |
| D9 | **Cell architecture: Kay between cells, Clean inside** |
| D10 | Reads: Application knows EF Core, not SQL Server |
| D11 | The **ribosome**: generic CRUD for prokaryotic cells |
| D12 | An order across two cells: **saga with compensation** |
| D13 | **Three read strategies** (Translated, Hybrid, Native) |

---

# Part V · The cell organism (`prototipo-celular`)

> Full docs: [`api/prototipo-celular/README.md`](api/prototipo-celular/README.md) · [`api/docs/arquitectura-celular.md`](api/docs/arquitectura-celular.md)

## Kay outside, Clean inside

A **.NET 11 modular monolith** that reads, manipulates and analyzes the 9 Musa tables, organized with Alan Kay's three analogies:

| Kay's analogy | In the code |
|---|---|
| **Cells that only talk through messages** (biology, Smalltalk) | Each business area is a cell that owns its tables. Cells talk through a **membrane** (`*.Contracts`) and **hormones** (events on a bus). If one cell gets sick, the organism keeps living |
| **The desktop** (Xerox PARC: windows as sheets, direct manipulation) | `wwwroot/index.html`, no framework: one draggable, editable window per table, drawn **from the schema** the ribosome reads from the EF model |
| **The Dynabook** (the computer as a notebook to think with) | Each of the 100 exercises can be **run**: official T-SQL, the SQL EF really produced, time and rows |

```mermaid
flowchart TB
    subgraph API["Musa.Api · composition root"]
        EP["Endpoints<br/>Consultas · Organismo · Experimentos"]
        UI["wwwroot/index.html<br/>desktop + Dynabook"]
    end
    subgraph CELLS["Cells · src/Modules"]
        ORG["Organización<br/>prokaryote"]
        CLI["Clientes<br/>prokaryote"]
        CAT["Catálogo<br/>eukaryote: Contracts · Domain · Application · Infrastructure"]
        VEN["Ventas<br/>eukaryote"]
        NOT["Notificaciones<br/>reacts only"]
        CON["Consultas<br/>read-only, all 9 tables"]
    end
    subgraph BB["Building blocks"]
        SK["SharedKernel<br/>Result · Error · Entidad"]
        MSG["Messaging<br/>bus + microscope"]
        PER["Persistencia<br/>conventions · ECG · immune system"]
        RIB["Ribosoma<br/>generic CRUD"]
    end
    EP --> CELLS
    VEN -- "membrane: Catalogo.Contracts" --> CAT
    CAT -. "PrecioActualizado · StockAgotado · ObraCatalogada" .-> MSG
    VEN -. "PedidoCreado · PedidoEstadoCambiado" .-> MSG
    MSG -. "hormones" .-> NOT
    ORG --> RIB
    CLI --> RIB
    CELLS --> PER --> DB[("Musa")]
```

![The end-to-end walk through the desktop](api/prototipo-celular/imgs/flujo-escritorio.png)

## Cells and building blocks

| Cell | Type | Owns | Writes through | Releases (hormones) |
|---|---|---|---|---|
| **Organización** | prokaryote (1 project) | `Paises`, `Sucursales`, `Empleados` | the **ribosome** (CRUD generated from the EF model) | `CelulaModificada` |
| **Clientes** | prokaryote | `TiposCliente`, `Clientes` | the ribosome | `CelulaModificada` |
| **Catálogo** | eukaryote (4 projects) | `Categorias`, `Productos` | categories: ribosome · works: domain use cases (`Obra`, `Precio`) | `PrecioActualizado`, `StockAgotado`, `ObraCatalogada` |
| **Ventas** | eukaryote | `Pedidos`, `DetallePedidos` | use cases: create-order saga, state machine, maintenance | `PedidoCreado`, `PedidoEstadoCambiado` |
| **Notificaciones** | prokaryote | — | reacts only: receipts, alerts, restock, **price audit** | — |
| **Consultas** | read-only | the 9 tables | never writes (`SaveChanges` throws) | — |

| Building block | Biology | Responsibility |
|---|---|---|
| `Musa.SharedKernel` | genetic code | `Result`, `Error`, `Entidad` |
| `Musa.Messaging` | bloodstream | In-memory bus with compiled delegates; the **microscope**, which streams hormones over Server-Sent Events with one bounded `DropOldest` channel per viewer, so watching never slows the organism |
| `Musa.Persistencia` | ECG + immune system | EF conventions; the **electrocardiogram** (an EF interceptor with `AsyncLocal` that captures the real SQL); the **immune system** that turns SQL errors (duplicate, FK in use, unavailable) into 400/409/503 |
| `Musa.Ribosoma` | ribosome | Generic CRUD from the EF model: keyset paging with an opaque Base64Url cursor, search, sort, validation, expression trees built at runtime |

Without `MUSA_CONN` the organism still starts: Catálogo and Ventas use **in-memory adapters** (works 1, 21 and 29), and anything that needs the database answers **503** with a clear message.

## The six laws of the organism

| # | Law | World | How .NET enforces it |
|---|---|---|---|
| 1 | Inside a cell, everything depends **toward the domain** | Clean | `Domain` has no layer references; `Infrastructure → Application → Domain` |
| 2 | A cell only references the **membranes** of other cells | Kay | `Ventas.Application → Catalogo.Contracts` ✅ · `→ Catalogo.Domain` ❌ |
| 3 | Implementations are `internal` | Kay | `internal sealed` services, repositories and receivers, exposed only through DI |
| 4 | Each cell owns its data; no JOIN across cytoplasms | Kay | One `DbContext` per cell; Ventas **asks for** or **copies** a work's name |
| 5 | DTOs and hormones cross the membrane, **never entities** | Kay + Clean | `ObraEnVenta`, not `Obra` |
| 6 | Hormones are past-tense, immutable facts | Kay | `sealed record PedidoCreado(...)`; a change is a new version |

Growth stages: the laws live in code today (the FKs still protect integrity) → one schema per cell (`ALTER SCHEMA ventas TRANSFER dbo.Pedidos`) → remove cross-cell FKs and move to eventual consistency → **mitosis**, where a cell becomes a service.

## Read strategies: Traducida · Híbrida · Nativa

Each of the **89 read exercises** (1–69, 79–94, 96–100) is an `Ejercicio` with its official T-SQL and one strategy (D13):

| Strategy | What runs where | Example |
|---|---|---|
| **Traducida** (translated) | The whole LINQ query becomes one `SELECT` | joins, aggregates, `CASE` |
| **Híbrida** (hybrid) | SQL groups and returns few rows; C# finishes what EF cannot translate | `RANK`, `DENSE_RANK`, `NTILE`, `LAG`/`LEAD`, `ROLLUP`, percentiles (exercise 43) |
| **Nativa** (native) | `Database.SqlQuery` with a parameterized `FormattableString` | `PERCENTILE_CONT` (exercise 87) |

**One test per exercise compares its rows with the official T-SQL** on the same database. SQL semantics are reproduced explicitly in C# through `ComoSql` (SQL Server's rounding, integer `AVG` that truncates). Exercises **40** and **83** deliberately add a `ClienteID` tiebreaker, because a `TOP` or `NTILE` over ties is not deterministic; exercises that create objects (61–65, 97, 98, 100) are compared with their inline version so the database is never modified.

The **write exercises** (70–78, 89 part 2, 95, 99) are real use cases in Catálogo and Ventas; `GET /api/organismo/experimentos` maps each one to its endpoint and explains why.

## Saga: buying a work

Exercises 70 and 72 as an architecture (D12): Catálogo reserves stock **atomically**, Ventas saves the order, and any failure **compensates**.

```mermaid
sequenceDiagram
    autonumber
    actor C as Client
    participant V as Ventas · CrearPedido
    participant K as Catálogo (membrane)
    participant DB as Musa
    participant B as Bus
    participant N as Notificaciones
    C->>V: POST /api/pedidos {cliente, sucursal, empleado, líneas}
    loop each line
        V->>K: reserve(productoId, cantidad)
        K->>DB: UPDATE Productos SET Stock = Stock - n WHERE Stock >= n
        alt 1 row affected
            K-->>V: reserved
        else 0 rows
            K-->>V: insufficient stock
            V->>K: release previous lines (compensation)
            V-->>C: 409, nothing was decremented
        end
    end
    V->>DB: INSERT Pedidos + DetallePedidos
    V-)B: PedidoCreado
    B-)N: receipt and alerts
    V-->>C: 201 Created
```

Compensations run with `CancellationToken.None` on purpose (a cancelled request must still undo its reservations), and EF's retrying execution strategy wraps the transaction. `POST /api/organismo/experimentos/concurrencia?productoId=14&compradores=20` fires 20 concurrent buyers: **never an oversell**, and the stock is returned at the end.

## Endpoint catalog

Base URL `http://localhost:5162/api`. Desktop deep links: `/#dynabook-43`, `/#obras`, `/#pedidos`, `/#microscopio`, `/#signos`, `/#experimentos`.

| Area | Endpoint | What it shows |
|---|---|---|
| Ribosome | `GET /clientes/clientes?buscar=Vargas&orden=-apellido&tamano=5` | Search, sort, keyset paging with an opaque cursor |
| | `POST /organizacion/paises` with an existing code | `409 Base.Duplicado` from the immune system |
| | `DELETE /organizacion/paises/1` | `409 Base.EnUso` (FK in use) |
| Ventas | `POST /pedidos` · `POST /pedidos/{id}/enviar` · `POST /pedidos/{id}/cancelar` | Saga, state machine; cancelling returns stock |
| Dynabook | `GET /consultas/ejercicios/{n}` | Rows, official T-SQL, real SQL, time, strategy |
| Organism | `GET /organismo/hormonas` (SSE) | The microscope: live hormones |
| | `GET /organismo/signos-vitales` | GC generations, LOH/POH, pauses; `new` vs `ArrayPool` |
| | `GET /organismo/experimentos` · `POST /organismo/experimentos/concurrencia` | Write exercises mapped to endpoints; exercise 95 live |

## Advanced C# map

| Concept | File |
|---|---|
| `Span<T>`, `stackalloc`, `ArrayPool`, `Base64Url`, `Utf8Formatter` | `Musa.Ribosoma/Cursor.cs` · exercise 84 |
| `ref struct` over `ReadOnlySpan<char>` | `Catalogo.Application/ImportarCatalogo.cs` (`LectorCsv`) |
| `Utf8JsonReader`, `"…"u8`, source-generated JSON | `NivelMuyAvanzado.cs` (exercise 98) |
| `unsafe`, pointers, `[LibraryImport]`, `NativeLibrary` | `Musa.Api/Nativo.cs` |
| Expression trees at runtime, `MakeGenericMethod`, parameters vs literals | `Musa.Ribosoma/ArnMensajero.cs` |
| Compiled delegates instead of `MethodInfo.Invoke` | `Musa.Messaging/BusEnMemoria.cs` |
| Covariance (`IQueryable<out T>`) and contravariance (`IReceptor<in T>`) | `Ejercicio.cs`, `Mensajes.cs` |
| Static abstract members (`IParsable<T>`), per-type static caches, `LazyInitializer` | `ArnMensajero<TEntidad>` |
| `[GeneratedRegex]`, `FrozenDictionary`, `OrderedDictionary<K,V>`, `System.Threading.Lock` | `SistemaInmune.cs`, `Biblioteca.cs`, exercise 90 |
| Iterators, async iterators, `[EnumeratorCancellation]` | `Ventanas/Ventana.cs`, `Microscopio.MirarAsync` |
| `AsyncLocal<T>`, `ValueTask` | `Musa.Persistencia/Electrocardiograma.cs` |
| Bounded `Channel<T>` with `DropOldest`, `SemaphoreSlim` as a bulkhead, `Interlocked` | `BusEnMemoria.cs`, the concurrency experiment |
| Pattern matching (tuple, relational, property, list), records, `with` | `Pedido.Avanzar`, `SegmentoRfmDe`, `Obra.PuedeReservar` |
| `IEnumerable` vs `IQueryable`, deferred execution, `HasDbFunction`, `TagWith`, `ToQueryString` | `Conceptos/ConceptosAvanzados.cs`, `ComoSql.cs`, `MusaDbContext.cs` |

---

# Part VI · The console demo (`demo-consola`)

> Full docs: [`README.md`](api/demo-consola/README.md) · [`ARCHITECTURE.md`](api/demo-consola/ARCHITECTURE.md) · [`docs/evolucion.md`](api/demo-consola/docs/evolucion.md) · [`docs/mapa-mental.md`](api/demo-consola/docs/mapa-mental.md) · [`docs/asyncapi.yaml`](api/demo-consola/docs/asyncapi.yaml)

A demo for a client: **how an online art store can grow without being rewritten**. It uses real Musa rows (copied in memory, or read-only from the database) and one concept per scene. Every structural change follows the same ritual: **glossary → pin current behavior with tests → expand → switch reads → contract**.

## 42 scenes in four arcs

| Arc | Scenes | Highlights |
|---|---|---|
| **Design principles** | 1–11 | Kay's cells and messages (`Pedido` accepts or rejects messages), the OOP pillars, interface vs abstract class, SOLID (with a Liskov violation on purpose), DI lifetimes, `async`/`WhenAll`/cancellation, async vs parallel (`Parallel.For` over 1 M lines), events and a bus, Rx.NET (`Buffer`, `Scan`, `Throttle`), cohesion and coupling, composition over inheritance |
| **Evolving the model** | 12–14 | A new requirement (sales by region or province: glossary, (country, city) mapping, snapshot on the order), an org chart with recursion and cycle rejection, **variants** (the default variant inherits the product id, so nothing old changes) |
| **Growing the business** | 15–19, 21–26, 29, 31, 39 | An external provider behind an anti-corruption adapter (REST Countries retired v3.1 *while the scene was being written*), `Dinero` with currency, Musa as **seller #1** of a marketplace, unique works with **atomic reservation** (200 buyers → 1 owner), creators and authorship, online orders that survive reports, curation as a projection, negotiation as its own cell, **settlements** with a human signature and idempotency keys, per-sub-order state, thresholds per currency, single-use agreements, negotiating a unique piece, shipping by capability |
| **Distributing safely** | 20, 27–28, 30, 32–38, 40–42 | Idempotent receivers (inbox), **transactional outbox**, retries and per-receiver **dead letters**, a real **RabbitMQ** adapter, a receiver in **another process**, an explicit **v0/v1 contract** in AsyncAPI, permanent vs transient failures, a **shared SQL inbox**, contract-only sharing, one queue per receiver, ports on the consumer side, **Azure Service Bus**, **Amazon SQS**, and **end-to-end tracing** |

## Messaging guarantees

```mermaid
flowchart LR
    subgraph P["Producer: create order"]
        A["Pedido + hormones<br/>saved together"] --> OB[("Outbox")]
        OB --> R["Relay<br/>in order · stops at the first failure<br/>3 failures → dead letters"]
    end
    R -- "envelope: EventoId · Type · musa-version<br/>OcurrioEn · traceparent" --> BUS{{"Bus<br/>in-memory · RabbitMQ · Service Bus · SQS"}}
    BUS --> Q1["one queue per receiver<br/>(order kept per receiver)"]
    Q1 --> IB[("Inbox<br/>PK (Receptor, EventoId)")]
    IB -->|"new"| H["Receiver effect"]
    IB -->|"duplicate"| X["ignored: one effect"]
    H -->|"transient error"| RT["retry with backoff"]
    H -->|"FallaPermanente"| DL["dead letters<br/>per receiver, with the reason"]
    DL -->|"human action"| RT
```

| Guarantee | Mechanism | Decision |
|---|---|---|
| No order without its message | Outbox in the same transaction + relay | DC23 |
| At-least-once delivery without double effects | Inbox per receiver (`EventoId`); a shared SQL inbox across instances | DC22, DC39 |
| A slow receiver does not block the others | One queue per receiver; order kept per receiver | DC41 |
| Failures are classified, not guessed | `FallaPermanente` + `PoliticaDeReintentos.EsPermanente` | DC33, DC38 |
| Contracts evolve without breaking readers | Explicit v1 writer, tolerant reader (v0 + v1), recorded payloads checked byte by byte, AsyncAPI | DC21, DC25 |
| Only the contract is shared between processes | `Musa.Contratos` + `Musa.Plataforma`; `DependenciasEntreProcesosTests` guards the references | DC40 |
| A request can be followed across processes | `System.Diagnostics.Activity`, `messaging.*` names, W3C `traceparent` in every transport's headers and stored with outbox rows | DC46 |

## Transports: one contract, four brokers

| Transport | Project | How it maps | How it is tested |
|---|---|---|---|
| In memory | `Musa.Plataforma` | One `Channel` per receiver | Unit tests |
| **RabbitMQ** | `Musa.Plataforma` (`BusRabbitMq`) | Topic exchange `musa.hormonas`, quorum queue `musa.<Receptor>.<Tipo>`, dead-letter exchange `musa.muertos`, publisher confirms, delivery count kept by the adapter | The same contract tests against RabbitMQ 4 (Testcontainers) |
| **Azure Service Bus** | `Musa.Plataforma.ServiceBus` | Topic, one subscription per receiver filtered by `Subject`, native `DeliveryCount` and dead-letter subqueue | Contract 6/6 against the official emulator |
| **Amazon SQS** | `Musa.Plataforma.Sqs` | One queue (+ DLQ) per receiver and type; fan-out with SNS (AWS, LocalStack) or by queue name (ElasticMQ); `ApproximateReceiveCount` | Contract 6/6 against ElasticMQ; LocalStack and AWS on their branches |

```bash
docker run -d --rm --name musa-rabbit -p 5672:5672 rabbitmq:4-management
MUSA_BUS=amqp://guest:guest@localhost:5672 dotnet run --project src/Musa.Demo -- --todas
# Notificaciones in its own process (scene 32), in two terminals:
MUSA_BUS=amqp://guest:guest@localhost:5672 dotnet run --project src/Musa.Notificaciones
MUSA_BUS=amqp://guest:guest@localhost:5672 MUSA_RECEPTORES_REMOTOS=Notificaciones dotnet run --project src/Musa.Demo -- --escena 8
```

The broker ladder (DC24): in-process → outbox in-process → a managed broker when a receiver lives in another process → streaming (Kafka) only to replay history or for high volume. Kafka or microservices from day one are explicitly rejected.

## Decisions, risks and fitness functions

[`ARCHITECTURE.md`](api/demo-consola/ARCHITECTURE.md) records every decision with **what was rejected** and **when to revisit it**. A selection:

| # | Decision | Rejected |
|---|---|---|
| DC2 | Real Musa rows in memory; SQL only reads | invented data; writing to the client's database |
| DC6 | Data before deployments: regions and variants are rows | `if (pais == "CL")` |
| DC18 | `Dinero` value object; mixing currencies throws | `decimal` with a currency column "beside it" |
| DC20 | A unique copy + **atomic** reservation (`UPDATE` with `@@ROWCOUNT = 1`) | a stock counter of 1; read, then write |
| DC27 | Branch and employee become optional together (counter or online); reports use `LEFT JOIN` | a fake "web employee" |
| DC30 | Settlements: the system proposes, a **person signs**, payment happens later with an idempotency key, an append-only ledger | paying in the approval step; fixing balances with `UPDATE` |
| DC35 | RabbitMQ as an adapter of `IBusDeEventos`, chosen at the composition root | counting with `x-delivery-count`; infinite requeue |
| DC37 | Move a cell, do not rewrite it: same receiver name, competing consumers | HTTP between processes |

Open risks include R5 (loading whole catalogs to use one row), R10 (notification spam at social scale), R13 (provider rate limits), R14 (personal data sent to third parties) and R21 (unbounded channels, no back-pressure). Resolved risks keep their history (R1–R4, R6, R7, R15–R20).

**Fitness functions** guard what must not regress: characterization tests of the original scenes (`ComportamientoActualTests`), variant integrity (`VarianteTests`), cross-process dependency rules, recorded contract payloads, and the bus contract every transport must pass.

---

## Testing strategy

| Suite | Size | Needs | Checks |
|---|---:|---|---|
| `Musa.Consultas.Tests` | 211 tests across both prototype suites | `MUSA_CONN` (skipped otherwise) | The 89 read exercises row by row vs the official T-SQL; window helpers; SQL concepts |
| `Musa.Organismo.Tests` | ↑ | `MUSA_CONN` for database tests | Cells, saga and compensation, immune system, model ("DNA") tests |
| `Musa.Demo.Tests` | 198 test methods | nothing | Domain, scenes, fitness functions, contracts |
| `Musa.Demo.IntegracionTests` | 48 test methods | Docker (skipped otherwise) | The bus contract against RabbitMQ (Testcontainers), the Service Bus emulator, ElasticMQ, a real second process |

**Rule for any test that writes to Musa:** leave it exactly as it was (200 orders, 597 lines, 12 countries, 39 products) and **reseed the `IDENTITY` columns**.

## Tech stack

| Area | Technology | Version |
|---|---|---|
| Database | SQL Server Developer in Docker (`linux/amd64`) | 2022 |
| | PostgreSQL | scripts only |
| Runtime | .NET (`prototipo-celular` / `demo-consola`) | 11 / 10, with `Nullable` and `TreatWarningsAsErrors` |
| Data access | EF Core SqlServer · Microsoft.Data.SqlClient | 10.0.16 · 6.1.8 |
| Web | ASP.NET Core Minimal APIs, OpenAPI, Swashbuckle UI | 11.0.x |
| Messaging | RabbitMQ.Client · Azure.Messaging.ServiceBus · AWSSDK.SQS / SNS | 7.3.1 · 7.21.0 · 4.1.100.1 |
| Reactive and hosting | System.Reactive · Microsoft.Extensions.Hosting · Http.Resilience | 6.0.1 · 10.0.x |
| Tests | xUnit · Testcontainers.RabbitMq · Mvc.Testing · coverlet | 2.9.3 · 4.17.0 · 11.0.0 · 6.0.4 |
| Contracts | AsyncAPI | 3.0.0 |

## Branches and history

Git flow: `features/*` → `develop` → `main`. As of 2026-12-23 **`main` and `develop` have the same content** (141 commits since 2026-12-10).

| Branch group | Content | State |
|---|---|---|
| `features/UNKNOWN`, `relevant-info`, `advanced-sql` | 3VL notes, first CTEs, advanced SQL | merged (`UNKNOWN` keeps 2 extra commits) |
| `features/architecture-step-1` | Musa API architecture: Kay cells, Clean inside | merged |
| `features/PhilosophyI`, `Philosophy2` … `Philosophy21` | Demo scenes 12–39, one concept per branch | merged |
| `features/BrokerServiceBus`, `BrokerSqsElasticMQ`, `BrokerSqsLocalStack`, `BrokerSqsAws` | Scenes 40–41: managed brokers | merged |
| `features/Observabilidad`, `MapaMental` | Scene 42 (tracing) and the mind map | merged |
| `features/LinqConsultas` | The full cell organism: 100 exercises in C#, desktop, Dynabook, 211 tests | merged |
| `features/Pendientes` | Pending items after integrating scenes 1–42 | 1 commit ahead |
| `features/cell-biology` | Practice: the 2024 branch report (`sqlserver/practice.sql`) | 1 commit ahead |

## Conventions and safety rules

- **Secrets never live in the repo:** `MSSQL_SA_PASSWORD` comes from `.env`; connection strings come from `MUSA_CONN`, `dotnet user-secrets` or the environment. Never print the password, not even in logs.
- **The demo never modifies the client's database** (read-only); the prototype's tests restore it.
- **Expected errors are values** (`Result` / `Resultado`); exceptions are for bugs.
- **Comments in Spanish** that explain the *why*, often with the ✓/✗ alternative that was rejected.
- **Spanish domain names** in code (`Pedido`, `Sucursal`, `Obra`) so the code reads like the business.
- **No `if` on ids or countries:** when the business varies, it is data.

---

## Roadmap

**SQL**
- [x] Greatest-per-group with an anti-join · three-valued logic and `NULL` traps
- [x] Musa database (SQL Server in Docker + PostgreSQL scripts), 100 exercises in both dialects
- [x] Column-level functions and CTE ideas (`conceptos/`)
- [x] Personal practice · Nivel Básico 1–20
- [ ] Personal practice · Nivel Medio 21–40 (in progress)
- [ ] Practice: 2024 branch report for South and Central America (`sqlserver/practice.sql`)
- [ ] Window functions by hand · 41–60
- [ ] Recursive CTEs · exercise 81 (first review in `revisiones/`)
- [ ] Indexes and execution plans

**From SQL to .NET**
- [x] Study path and the 9-phase API guide with D1–D13
- [x] Cell organism: 6 cells, ribosome, saga, Dynabook, desktop, 211 tests
- [x] The 100 exercises solved in C# and verified against T-SQL
- [x] Console demo: 42 scenes, outbox/inbox, dead letters, contracts, RabbitMQ, Service Bus, SQS, tracing
- [ ] Outbox in the cell organism (D12)
- [ ] Architecture tests for the six laws (NetArchTest or ArchUnitNET)
- [ ] An OpenTelemetry exporter for the demo traces (collector, Jaeger or the Aspire dashboard)
- [ ] API phase 1 written by hand from the guide, then phases 2–9

---

## License

Distributed under the **Apache License 2.0**. See [`LICENSE`](LICENSE).

<div align="center">

---

<sub>Made with coffee, curiosity and a lot of <code>NULL</code>s · <b>SQLDeep</b></sub>

*If this helped you understand SQL a little deeper, leave a star!*

</div>
