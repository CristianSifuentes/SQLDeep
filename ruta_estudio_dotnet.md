# Ruta de estudio: de SQL a una API de Musa

Plan para pasar de las consultas SQL sobre **Musa** a una aplicación en C# que use esa base. Los cursos son de [NetMentor](https://www.netmentor.es), gratis y en español.

> Revisado el 2026-12-14 a partir del índice de cada curso (no del contenido de las lecciones).

## Orden recomendado
- [ ] **1. SQL con Musa** (en curso): ejercicios en `sqlserver/` y `postgresql/`, conceptos en `conceptos/`.
- [ ] **2. [Programación intermedia](https://www.netmentor.es/curso/programacion-intermedia)**: POO, generics y LINQ.
- [ ] **3. [Programación avanzada](https://www.netmentor.es/curso/programacion-avanzada)**: asíncrono, patrón Result y conexión a una base.
- [ ] **4. [Entity Framework Core](https://www.netmentor.es/curso/curso-entity-framework)**: conectar C# con la base `Musa` en Docker.
- [ ] **5. [Web API](https://www.netmentor.es/curso/programacion-web-csharp)**: exponer Musa como API REST.

---

## 2. Programación intermedia (36 lecciones, feb 2024)
No trata bases de datos. Lo más importante para después:

| Lección | Para qué sirve en Musa |
|---|---|
| 1–4, 7 Herencia, polimorfismo, encapsulamiento, interfaces, clases abstractas | Modelar las entidades (`Producto`, `Pedido`, `Cliente`…) |
| 11 Tipos nullables · 24 Comprobar nulos | Columnas que aceptan NULL: `Telefono`, `Notas` |
| 15 Generics | Base del repositorio genérico (EF, lección 15) |
| **19 LINQ** | Reescribir tus consultas SQL en C#: `Where`, `GroupBy`, `OrderBy` |
| 17, 18, 30 Tests unitarios, mocks, stubs y fakes | Probar la lógica sin la base |
| 27, 28 Listas y diccionarios | Trabajar con los resultados en memoria |

## 3. Programación avanzada (24 lecciones, feb 2024)

| Lección | Para qué sirve en Musa |
|---|---|
| 3 Expresiones lambda | Indispensable para LINQ y EF |
| **6 Conectar base de datos MySQL con .NET Core** | Lo mismo pero contra `musa-sqlserver` |
| **7 Programación asíncrona** · 22 ValueTask · 24 Por qué usar código asíncrono | Todas las consultas de EF se hacen `async` |
| 9 Patrón Result | Devolver "pedido creado" o "sin stock" sin excepciones |
| 10, 21 Tests de integración con Docker | Probar consultas contra una base real en un contenedor |
| 11 IDisposable | Entender por qué el `DbContext` se libera |
| 17 Logs | Ver el SQL que genera EF |

## 4. Entity Framework Core (24 lecciones, abr 2024) ⭐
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

## 5. Web API (23 lecciones, mar 2024)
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

---

## Notas
- Los cursos son de 2024; las versiones de .NET y EF Core pueden haber cambiado.
- La base para practicar es la de SQL Server en Docker: contenedor `musa-sqlserver`, base `Musa`.
