# Ruta de estudio: de SQL a una API de Musa

Plan para pasar de las consultas SQL sobre **Musa** a una aplicación en C# que use esa base. Los cursos son de [NetMentor](https://www.netmentor.es), gratis y en español.

> Revisado el 2026-12-14 a partir del índice de cada curso (no del contenido de las lecciones).

## Orden recomendado
- [ ] **1. SQL con Musa** (en curso): ejercicios en `sqlserver/` y `postgresql/`, conceptos en `conceptos/`.
- [ ] **2. [Programación básica](https://www.netmentor.es/curso/programacion-basica)**: fundamentos de C#: variables, cadenas, fechas, listas, clases y excepciones.
- [ ] **3. [Programación intermedia](https://www.netmentor.es/curso/programacion-intermedia)**: POO, generics y LINQ.
- [ ] **4. [Programación avanzada](https://www.netmentor.es/curso/programacion-avanzada)**: asíncrono, patrón Result y conexión a una base.
- [ ] **5. [Entity Framework Core](https://www.netmentor.es/curso/curso-entity-framework)**: conectar C# con la base `Musa` en Docker.
  - **Laboratorio:** el proyecto `~/Documents/workspace/NET/Northwind` (rama `features/sql-improvements-entity`): Clean Architecture con EF Core 10 sobre las **9 tablas** de `Musa`, CRUD completo (54 endpoints) y consultas LINQ que replican tus ejercicios SQL.
- [ ] **6. [Web API](https://www.netmentor.es/curso/programacion-web-csharp)**: exponer Musa como API REST.
- [ ] **7. [Arquitecturas](https://www.netmentor.es/curso/arquitecturas)**: cómo organizar el código de la API de Musa para que siga siendo mantenible.
- [ ] **8. Construir la API de Musa** ([`api/README.md`](api/README.md)): 9 fases, de un CRUD a Clean Architecture completa, con los proyectos de referencia.
  - Antes de la fase 1 de la API, lee las lecciones 1 (Clean Architecture) y 3 (vertical).

---

## 2. Programación básica (18 lecciones, feb 2024)
No trata bases de datos, pero casi todo tiene un "gemelo" en lo que ya practicaste en SQL. Aprenderlo en paralelo refuerza las dos cosas.

| Lección | En SQL ya lo viste como… | Ejemplo con Musa |
|---|---|---|
| 1 Instalación del entorno | Docker + SQL Server | Instalar el SDK de .NET y crear una app de consola `Musa.Consola` |
| 2 Toma de decisiones (`if`, `switch`) | `CASE`, `IIF` (README 1.4) | Clasificar un pedido: `switch (estado) { case "Cancelado": … }` |
| 3 Variables y operadores | Tipos de columna (`INT`, `NVARCHAR`, `BIT`) | `int stock`, `string nombre`, `bool activo` |
| 4 Entrada y salida por consola | `SELECT` que muestra resultados | Pedir un `ClienteID` por teclado y mostrar su nombre |
| 5 Modo Debug | Ejecutar la consulta por partes | Ver paso a paso cómo se calcula el total de un pedido |
| **7 Caracteres y cadenas** | `UPPER`, `SUBSTRING`, `REPLACE`, `CONCAT` (README 1.1–1.3) | `nombrePais.ToUpper()`, `.Substring(1, 3)`, `$"{nombre} {apellido}"` (ejercicio 15) |
| **8 Arrays y listas** | Una tabla = muchas filas | `List<string> ciudades`: la lista del ejercicio 9 en memoria |
| **9 Fechas: DateTime y TimeSpan** | Rangos `>=` / `<`, `DATEDIFF` (ejercicios 4, 8, 17, 20) | Mismo patrón: `fecha >= inicio && fecha < finExclusivo`. Antigüedad = diferencia de fechas |
| 10 Ficheros | Los CSV de `cvs/` | Leer `06_Clientes.csv` línea por línea |
| 11 POO y clases | Una tabla = una clase | `class Producto { int ProductoId; string Nombre; decimal Precio; }` |
| 13 Modificadores de acceso | Permisos (`GRANT`) | Qué propiedades de `Cliente` se exponen y cuáles no |
| **14 Manejo de excepciones** | `TRY…CATCH`, `THROW` (ejercicios avanzados) | Capturar el error si un CSV trae un precio inválido (como `TRY_CAST`) |
| 15 Valor y referencia | — | Base para entender las entidades de EF más adelante |
| **16 Recursividad** | **CTE recursiva** (ejercicio 81, `conceptos/ideas_cte.md`) | Generar los 31 días de diciembre con un método que se llama a sí mismo |
| **18 Representar números** | `DECIMAL(10,2)` frente a `FLOAT` (ejercicios 14 y 16) | Usar `decimal`, nunca `double`, para `Precio` y `Total` |
| 6, 12, 17 Live coding | — | Ejercicios guiados del curso |

**Mini-proyecto sugerido al terminar:** una app de consola que lea `07_Productos.csv`, guarde los productos en una `List<Producto>` y muestre el mínimo, el máximo y el promedio de precio. Es el ejercicio 14, pero en C#.

## 3. Programación intermedia (36 lecciones, feb 2024)
No trata bases de datos. Lo más importante para después:

| Lección | Para qué sirve en Musa |
|---|---|
| 1–4, 7 Herencia, polimorfismo, encapsulamiento, interfaces, clases abstractas | Modelar las entidades (`Producto`, `Pedido`, `Cliente`…) |
| 11 Tipos nullables · 24 Comprobar nulos | Columnas que aceptan NULL: `Telefono`, `Notas` |
| 15 Generics | Base del repositorio genérico (EF, lección 15) |
| **19 LINQ** | Reescribir tus consultas SQL en C#: `Where`, `GroupBy`, `OrderBy` |
| 17, 18, 30 Tests unitarios, mocks, stubs y fakes | Probar la lógica sin la base |
| 27, 28 Listas y diccionarios | Trabajar con los resultados en memoria |

## 4. Programación avanzada (24 lecciones, feb 2024)

| Lección | Para qué sirve en Musa |
|---|---|
| 3 Expresiones lambda | Indispensable para LINQ y EF |
| **6 Conectar base de datos MySQL con .NET Core** | Lo mismo pero contra `musa-sqlserver` |
| **7 Programación asíncrona** · 22 ValueTask · 24 Por qué usar código asíncrono | Todas las consultas de EF se hacen `async` |
| 9 Patrón Result | Devolver "pedido creado" o "sin stock" sin excepciones |
| 10, 21 Tests de integración con Docker | Probar consultas contra una base real en un contenedor |
| 11 IDisposable | Entender por qué el `DbContext` se libera |
| 17 Logs | Ver el SQL que genera EF |

## 5. Entity Framework Core (24 lecciones, abr 2024) ⭐
El curso que conecta directamente con el trabajo en SQL. El índice no dice qué motor de base de datos usa.

| Bloque | Lecciones | En Musa |
|---|---|---|
| **Fundamentos** | 1 Qué es EF Core · 2 DbContext y DbSet · **3 Database First** · 4 Code First | La base `Musa` ya existe: lo natural es **Database First**, generar las clases desde las 9 tablas |
| **Esquema** | 5 Migraciones · 6 Datos iniciales · 7 Conectarse · **8 Claves foráneas** · 21 ID autonumérico vs UUID | Las FK de Musa son el ejemplo. `DetallePedidos` es la relación N:M entre Pedidos y Productos (el índice no dice si el curso cubre N:M). Los datos iniciales equivalen a los CSV |
| **Consultas** | 11 Consultas y manipulación · 13 IQueryable · **14 Lazy, eager y explicit loading** | Reescribir los 100 ejercicios en LINQ. La 14 explica el problema N+1: cargar 200 pedidos y después, uno por uno, su cliente |
| **SQL desde EF** | **16 SQL puro** · **23 Stored procedures** | Llamar `usp_CrearPedido` (ejercicio 72) o la CTE del calendario (ejercicio 81) desde C# |
| **Patrones** | 9 Repositorio · 10 Unit of Work · 15 Repositorio genérico | `PedidoRepository.ObtenerPorCliente(id, desde, hasta)` = ejercicio 8 |
| **Avanzado** | 12 Soft delete · 17 Interceptores · 18 Caché · **19 Concurrencia** · 22 Multi-tenant · 24 Entidades owned | Soft delete = la columna `Activo` que ya existe. Concurrencia = dos compradores con la última unidad de una obra. Multi-tenant = varias galerías vendiendo en Musa (idea de Farfetch) |
| **Tests** | 20 Unit test con DbContext | |

**No cubre (según los títulos):** transacciones explícitas, Dapper, Docker. Para Docker hay un [curso aparte](https://www.netmentor.es/curso/docker).

## 6. Web API (23 lecciones, mar 2024)
Construye el back end como API REST. Tampoco trata bases de datos: se apoya en EF.

| Lección | Para qué sirve en Musa |
|---|---|
| 1 API REST · 21 Diseño de APIs REST | Rutas como `/productos`, `/pedidos/{id}` |
| **2 Diferencia entre DTO y entidad** | La entidad `Producto` tiene `Stock` y `Activo`; el DTO público solo nombre, precio y categoría |
| 3 Estructura · 4 Inyección de dependencias | Registrar el `DbContext` y los repositorios |
| 8 Minimal APIs · 23 Minimal APIs en 2026 | Forma corta de crear los endpoints |
| 9 Configuración · 10 Options pattern | Cadena de conexión a `musa-sqlserver` sin escribirla en el código |
| 11 Tests con TestServer · 16 Ficheros `.http` | Probar los endpoints |
| 14 API Key · 15 Rate Limiting · 22 CORS · 5 Encriptar | Seguridad de una tienda en línea |
| 17 ProblemDetails · 20 Token de cancelación | Errores consistentes y cancelar consultas largas |
| 6 Caché con Redis · 18 GraphQL · 19 gRPC | Opcionales, para más adelante |

### Endpoints de Musa que salen de tus ejercicios
| Endpoint | Ejercicio SQL |
|---|---|
| `GET /pedidos?cliente=81&desde=…&hasta=…` | 8 · Pedidos de un cliente entre fechas |
| `GET /ventas/diario?mes=2024-12` | 81 · Calendario con CTE recursiva |
| `POST /pedidos` | 72 · `usp_CrearPedido` |
| `GET /productos?categoria=Pintura` | Básicos de filtros y JOIN |

## 7. Arquitecturas (8 lecciones, sep 2025)
Cómo estructurar una aplicación para que siga siendo mantenible. Es el curso más reciente de la ruta. La descripción también menciona monolito, microservicios, CQRS, Event Sourcing, Onion y TDD, pero solo como contexto, no como lecciones.

| Lección | Qué es | En la API de Musa |
|---|---|---|
| **1 Clean Architecture** | Capas concéntricas: el dominio en el centro, la base de datos y la API afuera | Se aplica **dentro de cada célula**: `Musa.Catalogo.Domain`, `.Application`, `.Infrastructure` (EF Core), con `Musa.Api` como organismo |
| 2 MVC | Modelo, vista y controlador | Los *controllers* de ASP.NET Core vienen de aquí (`ProductosController`) |
| **3 Arquitectura vertical** | Organizar por **funcionalidad**, no por capa técnica | Una carpeta por caso de uso: `Productos/Crear`, `Productos/Listar`, `Pedidos/Crear`. Es la más simple para empezar un CRUD |
| 4 Hexagonal | El núcleo define "puertos" (interfaces) y la infraestructura los implementa ("adaptadores") | `IProductoRepository` en el núcleo; la versión con EF Core afuera. Así se podría cambiar SQL Server por PostgreSQL sin tocar la lógica |
| 5 Core-Driven | Propuesta del autor centrada en el núcleo del negocio | Leer para comparar con Clean y Hexagonal |
| **6 Basada en eventos** | Los componentes se avisan con eventos en vez de llamarse directamente | `PedidoCreado` → descontar stock, enviar email, generar certificado de autenticidad |
| 7 MVVM | Patrón para interfaces de usuario | Solo si más adelante hay un front end (Blazor, MAUI) |
| **8 Domain Driven Design** | Modelar el código con el lenguaje del negocio | "Obra", "edición limitada", "galería", "comisión": las ideas de Farfetch encajan aquí |

**Decisión para Musa (actualizada el 2026-12-15):** lo mejor de dos mundos. **Alan Kay entre células** (módulos que solo se hablan por su membrana `*.Contracts` y por eventos) y **Clean Architecture dentro de cada célula**, adoptada gradualmente: CQRS, Result, dominio rico y eventos solo cuando una fase los necesite. Diseño en [`api/docs/arquitectura-celular.md`](api/docs/arquitectura-celular.md) (D9). Así se aprende lo que usan las empresas sin caer en la sobreingeniería que critica la lección 1. El porqué está en [`api/docs/decisiones.md`](api/docs/decisiones.md) (D1).

---

## 8. Construir la API de Musa (práctica)
Guía paso a paso: [`api/README.md`](api/README.md). Cada fase aplica lecciones de los cursos y técnicas de los proyectos de referencia.

| Fase | Qué construyes | Cursos que aplica | Proyecto de referencia |
|---|---|---|---|
| 1 | CRUD de Categorías | Web API 1–4, 9–10 · EF 2, 7, 8 · Arquitecturas 1 | Guía detallada |
| 2 | Productos: FK, filtros, paginación | EF 8, 11, 13, 14 | SmartPOS `PagedList` |
| 3 | Comandos y consultas + validación | Arquitecturas 3 · Intermedia 15 (generics) | jasontaylor `CreateTodoList.cs` |
| 4 | Result + ProblemDetails | Avanzada 9 (patrón Result) · Web API 17 | SmartPOS `Result.cs` |
| 5 | Dominio rico (Producto) | Arquitecturas 8 (DDD) · Intermedia 1–4 | SmartPOS `Product`, `Sku` |
| 6 | Pedidos, stock, eventos, auditoría | EF 17 (interceptores), 19 (concurrencia) · Arquitecturas 6 | jasontaylor interceptores |
| 7 | Reportes con SQL | EF 16 (SQL puro), 23 (stored procedures) | SmartPOS Dapper |
| 8 | Tests | Intermedia 17, 18, 30 · Avanzada 10 | EasyPOS · jasontaylor |
| 9 | Seguridad y operación | Web API 14, 15, 22 · Avanzada 17 (logs) | jasontaylor Aspire |

### Proyectos de referencia (en `~/Documents/workspace/NET/`)
| Proyecto | .NET | Estilo | Para qué mirarlo |
|---|---|---|---|
| `ferventurart/univo-clean-architecture` | 3.1 / 5 | Clean clásica, Razor Pages | Repositorio genérico + Specification |
| `ferventurart/EasyPOS` | 7 | Clean + MediatR + ErrorOr | Traducir errores a HTTP, primeros tests |
| `ferventurart/SmartPOS` ⭐ | 7 | Clean + DDD + CQRS | Dominio rico, Result, Unit of Work, Dapper, Outbox, JWT |
| `ferventurart/VerticalSliceArchitecture` | 9 | Vertical Slice (la alternativa) | `Directory.Build.props`, versiones centralizadas, Docker |
| `jasontaylordev/CleanArchitecture` ⭐ | 10 / 11 | Clean moderna, Minimal APIs | Interceptores, ProblemDetails, ADRs, tests contra base real |

**Lectura clave:** [NetMentor · Clean Architecture](https://www.netmentor.es/entrada/clean-architecture) frente al ADR-001 de jasontaylor (`docs/decisions/`): repositorios o DbContext directo. Resumido en `api/docs/decisiones.md` (D2).

---

## Laboratorio de EF Core y LINQ: Northwind
Proyecto propio (`~/Documents/workspace/NET/Northwind`, rama `features/sql-improvements-entity`) que pasó de un ejemplo con una sola entidad a las **9 tablas de Musa**, manteniendo su arquitectura (Domain · Application · Infrastructure · WebApi).

| Para practicar | Dónde | Lecciones de NetMentor |
|---|---|---|
| Entidades y navegaciones (1:N, N:M) | `Northwind.Domain/Entities/` | EF 2, 8 · Básica 11 |
| Mapear tablas existentes sin migraciones | `Northwind.Infrastructure/Data/Configurations/` | EF 3 (Database First), 7, 8 |
| Repositorio genérico y CRUD | `EfRepository<T>`, `CrudService<…>`, `CrudController<…>` | EF 9, 15 · Intermedia 15 (generics) |
| DTO frente a entidad, validación | `Northwind.Application/DTOs/` | Web API 2 |
| **LINQ** (Where, OrderBy, Select, Distinct, GroupBy, Sum, Take, joins por navegación) | `Northwind.Infrastructure/Repositories/ConsultasRepository.cs` (SQL equivalente en comentarios) | Intermedia 19 · EF 11, 13, 14 |
| Async y `CancellationToken` | Todos los repositorios y controllers | Avanzada 7 · Web API 20 |

**Cómo practicar:** toma un ejercicio de `sqlserver/Nivel Básico · 1–20`, escribe primero el SQL y después el LINQ en la sección "TU TURNO" de `ConsultasRepository.cs`. Compara los resultados en Swagger (`http://localhost:5043/swagger`).

## Notas
- Los cursos son de 2024 (Arquitecturas, de sep 2025); las versiones de .NET y EF Core pueden haber cambiado.
- La base para practicar es la de SQL Server en Docker: contenedor `musa-sqlserver`, base `Musa`.
