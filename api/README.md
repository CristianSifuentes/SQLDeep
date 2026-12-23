# API de Musa · Células de Alan Kay con Clean Architecture por dentro

Guía para que **tú** construyas la API REST de **Musa** (tienda online de arte) en **ASP.NET Core / .NET 11**, sobre la base `Musa` de SQL Server en Docker.

La construyes **por fases**: primero un CRUD simple que funcione, y en cada fase agregas una técnica de los proyectos de referencia. Así entiendes **por qué** existe cada pieza, en lugar de copiar una plantilla con todo de golpe.

## Lo mejor de los dos mundos
| | **Alan Kay** (entre células) | **Clean Architecture** (dentro de cada célula) |
|---|---|---|
| Responde | ¿Cómo se hablan las partes del sistema? | ¿Cómo se organiza cada parte por dentro? |
| Regla | Solo mensajes por la **membrana** (`*.Contracts`) | Las dependencias apuntan **hacia el dominio** |
| En Musa | Catálogo, Ventas, Inventario… son **células** | Cada célula tiene Domain · Application · Infrastructure |
| Escala | Agregas células sin tocar las demás; una puede volverse microservicio | Cada célula crece en reglas sin ensuciar la base de datos ni la API |

- **Fases 1–5:** construyes **la célula Catálogo** con Clean por dentro (todavía no hay otras células con quién hablar).
- **Fase 6 en adelante:** nacen Ventas e Inventario; aparecen las **membranas** y los mensajes (monolito modular).
- **Diseño completo:** [`docs/arquitectura-celular.md`](docs/arquitectura-celular.md) · **Prototipo que corre:** [`prototipo-celular/`](prototipo-celular/) (Catálogo y Ventas ya con capas Clean).
- **Decisiones y sus porqués:** [`docs/decisiones.md`](docs/decisiones.md).
- **Proyectos de referencia:** ver la sección [Referencias](#referencias) al final.

---

## Mapa de fases

| Fase | Qué construyes | Qué aprendes | Referencia principal |
|---|---|---|---|
| **1** | CRUD de `Categorias` | Capas, inyección de dependencias, EF Core, DTOs, códigos HTTP | Esta guía (detallada) |
| **2** | CRUD de `Productos` + filtros y paginación | Relaciones (FK), `Include`/proyecciones, query string | SmartPOS `GetCategories` + `PagedList` |
| **3** | Un comando o consulta por caso de uso + validación | CQRS, handlers, FluentValidation | jasontaylor `CreateTodoList.cs` |
| **4** | Errores como valores + ProblemDetails | Patrón Result, errores de dominio, `IExceptionHandler` | SmartPOS `Result.cs` · jasontaylor `ProblemDetailsExceptionHandler` |
| **5** | `Producto` con reglas propias | Dominio rico: fábricas, setters privados, value objects | SmartPOS `Product`, `Sku` · jasontaylor `Colour` |
| **6** | **Nacen las células Ventas e Inventario:** `Pedidos` con su detalle | Membranas (`*.Contracts`), mensajes entre células, eventos de dominio → hormonas, agregados, stock | `prototipo-celular/` · jasontaylor interceptores · tu ejercicio SQL 72 |
| **7** | Reportes de ventas | SQL puro o Dapper para lecturas: tus CTE y funciones de ventana | SmartPOS `ISqlConnectionFactory` · tu ejercicio SQL 81 |
| **8** | Tests | Unitarios (dominio), handlers con mocks y funcionales contra una base real | EasyPOS tests · jasontaylor `Application.FunctionalTests` |
| **9** | Seguridad y operación | JWT, Aspire, Docker, observabilidad | jasontaylor `AppHost` · SmartPOS Keycloak |

> 🎯 **Regla del proyecto:** no agregues una capa, interfaz o librería hasta que una fase la **necesite**. Es la crítica principal de NetMentor a Clean Architecture: demasiada ceremonia antes de tener lógica de negocio.

---

# FASE 1 · Célula Catálogo: CRUD de Categorías

## 0. La arquitectura en una imagen

```
 Musa.Api  ← ORGANISMO: entra el HTTP, arma las células (controllers, Program.cs)
   │
   └── src/Modules/Catalogo/          ← CÉLULA Catálogo
         ┌──────────────────────────────────────────┐
         │ Musa.Catalogo.Infrastructure  (EF Core)  │  ← organelos que hablan con SQL Server
         │   ┌──────────────────────────────────┐   │
         │   │ Musa.Catalogo.Application        │   │  ← casos de uso, DTOs, interfaces
         │   │   ┌──────────────────────────┐   │   │
         │   │   │ Musa.Catalogo.Domain     │   │   │  ← núcleo / ADN: Categoria
         │   │   └──────────────────────────┘   │   │
         │   └──────────────────────────────────┘   │
         └──────────────────────────────────────────┘
```

**Regla de oro (Clean):** dentro de la célula, las dependencias apuntan **hacia adentro**. `Domain` no conoce a nadie; `Application` solo conoce `Domain`; `Infrastructure` implementa lo que `Application` pide; `Api` arma todo.

**Regla de la membrana (Kay):** todavía no hay otras células, así que no hay `Musa.Catalogo.Contracts`. Nace en la fase 6, cuando Ventas necesite **pedirle** algo a Catálogo. Desde ya, piensa en los DTOs como lo que la célula muestra al exterior y en la entidad como su interior privado.

| Proyecto | Contiene | Depende de |
|---|---|---|
| `Musa.Catalogo.Domain` | Entidades: `Categoria` | nada |
| `Musa.Catalogo.Application` | DTOs, interfaz `ICategoriaRepository`, `CategoriaService` | Domain |
| `Musa.Catalogo.Infrastructure` | `CatalogoDbContext`, configuración EF, `CategoriaRepository` | Application |
| `Musa.Api` | `CategoriasController`, `Program.cs` | Application + Infrastructure |

## 1. Verificar el entorno
- [ ] `dotnet --list-sdks` → debe aparecer `11.0.x`.
- [ ] El contenedor `musa-sqlserver` está corriendo (`docker ps`).

## 2. Crear la solución y la configuración común
Desde la carpeta `SQLDeep/api/`:

```bash
dotnet new gitignore
dotnet new sln -n Musa          # crea Musa.slnx (formato XML nuevo desde .NET 10)
dotnet new buildprops           # crea Directory.Build.props
```

Edita `Directory.Build.props`. Lo que pongas aquí aplica a **todos** los proyectos (idea de VerticalSlice y jasontaylor):

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```
- `TreatWarningsAsErrors`: un warning no compila. Te obliga a manejar bien los `null` desde el día 1.

## 3. Crear los 4 proyectos
```bash
dotnet new classlib -n Musa.Catalogo.Domain         -o src/Modules/Catalogo/Musa.Catalogo.Domain
dotnet new classlib -n Musa.Catalogo.Application    -o src/Modules/Catalogo/Musa.Catalogo.Application
dotnet new classlib -n Musa.Catalogo.Infrastructure -o src/Modules/Catalogo/Musa.Catalogo.Infrastructure
dotnet new webapi   -n Musa.Api            -o src/Musa.Api --use-controllers

dotnet sln add src/Modules/Catalogo/Musa.Catalogo.Domain src/Modules/Catalogo/Musa.Catalogo.Application src/Modules/Catalogo/Musa.Catalogo.Infrastructure src/Musa.Api
```
- [ ] Borra los ejemplos: `Class1.cs` (en los 3 classlib), `WeatherForecast.cs` y `Controllers/WeatherForecastController.cs`.
- [ ] Opcional: borra de cada `.csproj` las líneas `TargetFramework`, `Nullable` e `ImplicitUsings`, porque ya están en `Directory.Build.props`.

## 4. Conectar los proyectos (las flechas del diagrama)
```bash
dotnet add src/Modules/Catalogo/Musa.Catalogo.Application    reference src/Modules/Catalogo/Musa.Catalogo.Domain
dotnet add src/Modules/Catalogo/Musa.Catalogo.Infrastructure reference src/Modules/Catalogo/Musa.Catalogo.Application
dotnet add src/Musa.Api            reference src/Modules/Catalogo/Musa.Catalogo.Application src/Modules/Catalogo/Musa.Catalogo.Infrastructure
```
- [ ] `dotnet build` → "Compilación correcta".

> 🧠 **Prueba de entendimiento:** ¿por qué `Domain` no tiene ningún `reference`?

## 5. Paquetes NuGet con versiones centralizadas
Todas las versiones van en un solo archivo, `Directory.Packages.props`, como en VerticalSlice y jasontaylor:

```bash
dotnet new packagesprops
```

⚠️ **Paso manual obligatorio:** la plantilla `webapi` ya trajo `Microsoft.AspNetCore.OpenApi` **con versión** en `Musa.Api.csproj`, y con versiones centralizadas eso da el error `NU1008`. Arréglalo:
1. En `src/Musa.Api/Musa.Api.csproj`, deja `<PackageReference Include="Microsoft.AspNetCore.OpenApi" />` (sin `Version`).
2. En `Directory.Packages.props`, dentro de un `<ItemGroup>`, agrega `<PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="11.0.0" />`.

Ahora instala los paquetes. `dotnet add package` escribe la versión en el lugar correcto solo:
```bash
dotnet add src/Modules/Catalogo/Musa.Catalogo.Infrastructure package Microsoft.EntityFrameworkCore.SqlServer
dotnet add src/Musa.Api            package Scalar.AspNetCore
```
- [ ] `Directory.Packages.props` tiene 3 `PackageVersion` y los `.csproj` solo `PackageReference` sin versión.
- EF Core va **solo** en Infrastructure: nadie más sabe que existe una base de datos.

---

## 6. Domain: la entidad
📄 `src/Modules/Catalogo/Musa.Catalogo.Domain/Entities/Categoria.cs`

| Columna SQL | Propiedad C# | Tipo C# |
|---|---|---|
| `CategoriaID` (INT IDENTITY) | `CategoriaId` | `int` |
| `NombreCategoria` (NVARCHAR(60) NOT NULL) | `NombreCategoria` | `string` |
| `Descripcion` (NVARCHAR(255) NULL) | `Descripcion` | `string?` ← el `?` = acepta NULL |

<details><summary>Ver esqueleto</summary>

```csharp
namespace Musa.Catalogo.Domain.Entities;

public class Categoria
{
    public int CategoriaId { get; set; }
    public string NombreCategoria { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
}
```
</details>

- [ ] Sin `using` de EF: el dominio es C# puro.
- En la fase 5 esta clase se vuelve "rica", con setters privados y un método `Crear`. Por ahora, simple.

## 7. Application: contratos y casos de uso
Carpeta `src/Modules/Catalogo/Musa.Catalogo.Application/Categorias/`. Se organiza **por funcionalidad**, no por tipo técnico: así se ve qué hace el sistema.

### 7.1 DTOs (`CategoriaDtos.cs`)
- `CategoriaDto(CategoriaId, NombreCategoria, Descripcion)` → lo que la API **devuelve**.
- `GuardarCategoriaRequest(NombreCategoria, Descripcion)` → lo que la API **recibe** en POST/PUT (sin ID: lo genera la base).
- Usa `record` y valida con atributos: `[Required, MaxLength(60)]` en el nombre y `[MaxLength(255)]` en la descripción (`using System.ComponentModel.DataAnnotations;`). Con `[ApiController]`, un JSON inválido devuelve **400** automáticamente.

> 🧠 **Por qué DTO y no la entidad:** controlas qué se expone. Mañana `Producto` tendrá `Stock` y no querrás mostrarlo al público.

### 7.2 Interfaz del repositorio (`ICategoriaRepository.cs`)
Métodos que la aplicación **necesita**, sin decir **cómo**:
`ListarAsync`, `ObtenerAsync(id)`, `AgregarAsync`, `GuardarCambiosAsync` y `EliminarAsync` (devuelve `bool`: `false` si no se pudo borrar).
Todos reciben `CancellationToken ct`: si el cliente cancela la petición, se cancela la consulta.

> ⚖️ **Decisión:** jasontaylor usa `IApplicationDbContext` (DbSet directo) en lugar de repositorios. Aquí usamos repositorio para que Application no dependa de EF. Lee el debate en [`docs/decisiones.md`](docs/decisiones.md#d2-repositorio-o-dbcontext-directo).

### 7.3 Servicio (`CategoriaService.cs`)
Recibe `ICategoriaRepository` por constructor (constructor primario: `public class CategoriaService(ICategoriaRepository repo)`).

| Método | Hace | Devuelve |
|---|---|---|
| `ListarAsync` | Trae todas y las convierte a DTO | `List<CategoriaDto>` |
| `ObtenerAsync(id)` | Busca una | `CategoriaDto?` (null = no existe) |
| `CrearAsync(req)` | Crea la entidad, la agrega y guarda | `CategoriaDto` con el ID nuevo |
| `ActualizarAsync(id, req)` | Busca, cambia campos, guarda | `bool` |
| `EliminarAsync(id)` | Busca y borra | enum `ResultadoEliminar { Eliminada, NoEncontrada, EnUso }` |

> 💡 `EnUso`: la categoría 1 (Pintura) tiene productos; la FK de `Productos` impide borrarla. Es el mismo error que viste en SQL.
> En la fase 3 este servicio se parte en un handler por método; en la fase 4 el enum se reemplaza por `Result`.

### 7.4 Registro (`src/Modules/Catalogo/Musa.Catalogo.Application/DependencyInjection.cs`)
Método de extensión `AddCatalogoApplication(this IServiceCollection services)` que registra `CategoriaService` como **Scoped** (una instancia por petición HTTP).
- [ ] `dotnet build`

## 8. Infrastructure: EF Core y SQL Server
### 8.1 DbContext (`Persistence/CatalogoDbContext.cs`)
- Hereda de `DbContext`, recibe `DbContextOptions<CatalogoDbContext>`.
- Expone `DbSet<Categoria> Categorias => Set<Categoria>();`
- En `OnModelCreating`: `ApplyConfigurationsFromAssembly(typeof(CatalogoDbContext).Assembly)`.

### 8.2 Mapeo (`Persistence/Configurations/CategoriaConfiguration.cs`)
Implementa `IEntityTypeConfiguration<Categoria>`. Aquí se "traduce" C# ↔ SQL:
- `ToTable("Categorias")`
- `HasKey(c => c.CategoriaId)` y `HasColumnName("CategoriaID")` (en SQL es `ID` en mayúsculas)
- `HasMaxLength(60).IsRequired()` para el nombre y `HasMaxLength(255)` para la descripción

> 🧠 **Sin migraciones:** la base ya existe (la creaste con los scripts SQL). EF solo la **lee y escribe**; no la crea. Ver [D6](docs/decisiones.md#d6-la-base-manda-sin-migraciones-al-inicio).

### 8.3 Repositorio (`Repositories/CategoriaRepository.cs`)
Implementa `ICategoriaRepository` con `CatalogoDbContext`:
- `ListarAsync` → `AsNoTracking()` (solo lectura, más rápido) + `OrderBy` + `ToListAsync`
- `ObtenerAsync` → `FirstOrDefaultAsync(c => c.CategoriaId == id)`
- `EliminarAsync` → `Remove` + `SaveChangesAsync` dentro de `try/catch (DbUpdateException)`: si salta, la FK lo impidió → `return false`.

### 8.4 Registro (`DependencyInjection.cs`)
`AddCatalogoModule(this IServiceCollection services, IConfiguration configuration)`: registra **la célula completa** con una sola llamada.
- `services.AddCatalogoApplication()` (los organelos de Application)
- `AddDbContext<CatalogoDbContext>(o => o.UseSqlServer(configuration.GetConnectionString("Musa")))`
- `AddScoped<ICategoriaRepository, CategoriaRepository>()` ← aquí se "enchufa" la implementación a la interfaz.
- [ ] `dotnet build`

## 9. Api: el controlador
📄 `src/Musa.Api/Controllers/CategoriasController.cs`
- `[ApiController]` y `[Route("api/[controller]")]` → `/api/categorias`.
- Recibe `CategoriaService` por constructor.

| Verbo | Ruta | Éxito | Error |
|---|---|---|---|
| GET | `/api/categorias` | 200 + lista | — |
| GET | `/api/categorias/{id:int}` | 200 + categoría | 404 |
| POST | `/api/categorias` | **201** + `Location` (`CreatedAtAction`) | 400 si el JSON es inválido |
| PUT | `/api/categorias/{id:int}` | **204** sin cuerpo | 404 |
| DELETE | `/api/categorias/{id:int}` | 204 | 404, o **409 Conflict** si tiene productos |

## 10. Program.cs: armar todo
Antes de `builder.Build()`:
```csharp
builder.Services.AddProblemDetails();                       // errores en formato estándar RFC 9457
builder.Services.AddCatalogoModule(builder.Configuration);   // la célula Catálogo entera
```
Después de `builder.Build()`:
```csharp
app.UseExceptionHandler();      // una excepción no controlada → 500 en formato ProblemDetails
app.UseStatusCodePages();       // 404/405 sin cuerpo → también con ProblemDetails
```
Y dentro de `if (app.Environment.IsDevelopment())`, después de `app.MapOpenApi();`:
```csharp
app.MapScalarApiReference();   // using Scalar.AspNetCore;
```

## 11. Cadena de conexión SIN escribir la contraseña en el código
**Nunca** pongas la contraseña en `appsettings.json` (se sube a GitHub). Usa **user-secrets**:

```bash
cd src/Musa.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Musa" "Server=localhost,1433;Database=Musa;User Id=sa;Password=<TU_PASSWORD>;TrustServerCertificate=True"
```
- `<TU_PASSWORD>` = la de tu archivo `SQLDeep/.env`.
- `TrustServerCertificate=True`: el SQL Server de Docker usa un certificado autofirmado (solo para desarrollo).
- [ ] `dotnet user-secrets list` muestra la cadena.

## 12. Ejecutar y probar
```bash
dotnet run --project src/Musa.Api --launch-profile http
```
- [ ] `http://localhost:<puerto>/scalar` → documentación interactiva.
- [ ] `GET /api/categorias` → las 8 categorías (Pintura, Escultura, …).
- [ ] `GET /api/categorias/99` → 404.
- [ ] `POST` con `{"nombreCategoria":"Arte Textil","descripcion":"Tapices y bordados"}` → 201 y el ID nuevo.
- [ ] `POST` con `{}` → **400** con el detalle de la validación.
- [ ] `PUT` a ese ID → 204. Compruébalo con GET.
- [ ] `DELETE` a ese ID → 204.
- [ ] `DELETE /api/categorias/1` → **409** (Pintura tiene productos).
- [ ] En SQL: `SELECT * FROM Categorias;`

✅ **Fin de la fase 1.** Haz commit antes de seguir.

---

# FASES 2 a 9 · Hoja de ruta

Cada fase dice el **objetivo**, **qué cambia**, **dónde mirarlo** en los proyectos de referencia y **cómo saber que terminaste**. El código lo escribes tú; si te trabas, pídeme una revisión como con los ejercicios SQL.

## FASE 2 · Productos: relaciones, filtros y paginación
**Objetivo:** un CRUD con FK y consultas con parámetros.
- `Producto` en Domain, con `CategoriaId` y una propiedad de navegación `Categoria`.
- `ProductoDto` con `NombreCategoria`: es tu JOIN, pero con LINQ (`Select` proyectando, o `Include`).
- `GET /api/productos?categoriaId=1&precioMin=50&precioMax=150&buscar=óleo&ordenarPor=precio&pagina=1&tamanio=10`
- Respuesta paginada: `{ items, pagina, tamanio, total }`.

**Dónde mirarlo:** SmartPOS `Domain/Abstractions/PagedList.cs` y `Categories/GetAll/GetCategoriesQueryHandler.cs`.
**Tus ejercicios SQL:** 2 (`> 500`), 7 (`LIKE '%Óleo%'`), 11 (rango de precios), 16 (valor de inventario).
- [ ] `?precioMin=50&precioMax=150` devuelve los mismos 15 productos que tu ejercicio 11.
- [ ] Crear un producto con `categoriaId=99` → 400 o 404, nunca 500.

## FASE 3 · Un caso de uso = un comando o consulta
**Objetivo:** partir `CategoriaService` en piezas pequeñas (CQRS).
- `Categorias/Crear/CrearCategoriaCommand.cs` + `CrearCategoriaHandler` (en el mismo archivo, como jasontaylor).
- `Categorias/Listar/ListarCategoriasQuery.cs` + handler.
- **Comandos** cambian datos; **consultas** solo leen (y pueden usar `AsNoTracking` o SQL).
- Validación con **FluentValidation** al lado del comando: `CrearCategoriaValidator`, con regla de **nombre único** usando `MustAsync`.
- **Sin MediatR al principio:** el controlador recibe el handler por inyección. Ver [D3](docs/decisiones.md#d3-servicio-handlers-o-mediatr).

**Dónde mirarlo:** jasontaylor `Application/TodoLists/Commands/CreateTodoList/` · SmartPOS `Application/Abstractions/Messaging/` · EasyPOS `Application/Customers/`.
- [ ] Cada carpeta de caso de uso se entiende sin abrir otras.
- [ ] POST con un nombre repetido → 400 con un mensaje claro.

## FASE 4 · Errores como valores + ProblemDetails
**Objetivo:** dejar de usar `bool`, `null` y enums para señalar errores.
- `Result` y `Result<T>` con `IsSuccess`, `Value` y `Error`.
- `Error(Codigo, Descripcion, Tipo)`, con tipos `NoEncontrado`, `Validacion` y `Conflicto`.
- Errores del dominio en un solo lugar: `CategoriaErrores.NoEncontrada`, `CategoriaErrores.EnUso`, `CategoriaErrores.NombreDuplicado`.
- Un solo traductor de `Error` → HTTP: NoEncontrado→404, Validacion→400, Conflicto→409.

**Dónde mirarlo:** SmartPOS `Domain/Abstractions/Result.cs` y `Error.cs` · EasyPOS `Web.API/Controllers/ApiController.cs` · jasontaylor `Web/Infrastructure/ProblemDetailsExceptionHandler.cs`.
- [ ] Ningún handler lanza excepciones para casos esperados (no existe, duplicado).
- [ ] Todas las respuestas de error tienen el mismo formato JSON.

## FASE 5 · Dominio rico: Producto con reglas
**Objetivo:** que el **dominio** impida estados inválidos, no el controlador.
- `Producto` con setters `private`, un constructor privado y un método de fábrica `Producto.Crear(...)` que devuelve `Result<Producto>`.
- **Value objects:**
  - `Precio`: nunca negativo, 2 decimales (tu `CHECK (precio >= 0)` del script SQL).
  - `CodigoProducto`: formato `PINT-001`, con un prefijo válido por categoría (`PINT-`, `ESC-`, `FOTO-`…).
- Métodos con intención: `producto.CambiarPrecio(nuevo)` y `producto.DescontarStock(cantidad)`, que falla si no alcanza.

**Dónde mirarlo:** SmartPOS `Domain/Products/Product.cs`, `Sku.cs`, `Shared/Money.cs` · jasontaylor `Domain/ValueObjects/Colour.cs` · EasyPOS `Domain/ValueObjects/PhoneNumber.cs`.
- [ ] Desde fuera del dominio no se puede asignar `producto.Precio = -5`.
- [ ] Tests unitarios del dominio (adelanto de la fase 8).

## FASE 6 · Pedidos: Musa se vuelve multicelular
**Objetivo:** un caso de uso con reglas reales **entre células**. Aquí se juntan los dos mundos.

**Kay (entre células):**
- Nace `Musa.Catalogo.Contracts` (membrana): `ICatalogoApi.ObtenerObraAsync(id)` devuelve un DTO `ObraEnVenta`, nunca la entidad.
- Nace la célula **Ventas** (`src/Modules/Ventas/`, con las mismas 4 capas + `Contracts`). `Ventas.Application` referencia **solo** `Catalogo.Contracts`, nunca `Catalogo.Domain`.
- Ventas **pide** el precio a Catálogo; no lee la tabla `Productos`.
- Ventas libera la **hormona** `PedidoCreado` (evento de integración) por un bus; Notificaciones la recibe **sin que Ventas la conozca**.
- Nuevos building blocks: `Musa.SharedKernel` (`Result`, `Error`, `Entidad`) y `Musa.Messaging` (bus).

**Clean (dentro de Ventas):**
- `Pedido` (agregado) con sus líneas. Solo se agregan con `pedido.AgregarLinea(...)`, que valida cantidad y repetidos.
- `PrecioUnitario` = precio **de hoy** copiado al pedido (tu regla de 2FN); `Total` calculado por el dominio.
- `pedido.Confirmar()` registra el **evento de dominio** `PedidoRealizado` (señal intracelular). El handler lo **traduce** a la hormona `PedidoCreado` al cruzar la membrana.
- Stock (célula Inventario), transacción y **auditoría** con un interceptor de EF (`Creado`, `CreadoPor`).

**Cómo crearlo con dotnet CLI:** [`prototipo-celular/README.md` → "Cómo se creó, paso a paso"](prototipo-celular/README.md#cómo-se-creó-paso-a-paso-dotnet-cli): los comandos para `Contracts`, la célula Ventas, `SharedKernel`, `Messaging` y las referencias entre células, más la receta para agregar células nuevas.

**Dónde mirarlo:** **`prototipo-celular/`** (Catálogo + Ventas + Notificaciones ya funcionando) · jasontaylor `Infrastructure/Data/Interceptors/` (auditoría + eventos), `Domain/Common/BaseAuditableEntity.cs` · SmartPOS `Domain/Abstractions/Entity.cs` (eventos) y `Infrastructure/Outbox/` (versión avanzada).
**Tu ejercicio SQL:** 72 (`usp_CrearPedido`, transacción + stock). Compara la versión SQL con la de C#.
- [ ] Pedir más unidades que el stock → 409 y **nada** queda guardado.
- [ ] Ideas de Farfetch para después: galerías como vendedoras, comisión por venta, obra única frente a edición.

## FASE 7 · Reportes: SQL puro donde SQL es mejor
**Objetivo:** usar lo que aprendiste en SQL para las lecturas pesadas.
- `GET /api/reportes/ventas-diarias?mes=2024-12` → tu **CTE recursiva** del ejercicio 81, con los días en cero incluidos.
- `GET /api/reportes/top-productos?anio=2024` → funciones de ventana (`RANK`, `SUM() OVER`).
- Opción A: `db.Database.SqlQuery<T>($"...")` de EF Core. Opción B: **Dapper** con `ISqlConnectionFactory`.
- Siempre con parámetros, **nunca** concatenando texto (inyección SQL).

**Dónde mirarlo:** SmartPOS `Application/Abstractions/Data/ISqlConnectionFactory.cs` e `Infrastructure/Data/SqlConnectionFactory.cs` · NetMentor EF lección 16 (SQL puro).
- [ ] El reporte de diciembre devuelve 31 filas y coincide con tu ejercicio 81.

## FASE 8 · Tests
| Nivel | Qué prueba | Herramientas | Referencia |
|---|---|---|---|
| Dominio | `Precio`, `CodigoProducto`, `Pedido.AgregarLinea` | xUnit + Shouldly | jasontaylor `tests/Domain.UnitTests` |
| Handlers | Lógica con dependencias simuladas | xUnit + Moq/NSubstitute | EasyPOS `tests/UnitTests` |
| Funcionales | Casos de uso contra un SQL Server **real** | Testcontainers o Aspire + Respawn | jasontaylor `tests/Application.FunctionalTests` |

```bash
dotnet new xunit -n Musa.Catalogo.Domain.UnitTests -o tests/Musa.Catalogo.Domain.UnitTests
dotnet sln add tests/Musa.Catalogo.Domain.UnitTests
dotnet add tests/Musa.Catalogo.Domain.UnitTests reference src/Modules/Catalogo/Musa.Catalogo.Domain
dotnet test
```
- [ ] Cada regla de la fase 5 tiene al menos un test.

## FASE 9 · Seguridad y operación
- **Autenticación JWT** y autorización por rol (cliente, empleado, administrador).
- **Aspire**: dashboard, logs y trazas (OpenTelemetry). Ojo: por defecto levanta su propio SQL Server, así que tendrás que apuntarlo a tu base.
- **Dockerfile** de la API y `docker compose` con API + SQL Server.
- **Health checks** (`/health`) y **rate limiting**.

**Dónde mirarlo:** jasontaylor `src/AppHost`, `src/ServiceDefaults` · SmartPOS `Infrastructure/Authentication/` · VerticalSlice `docker-compose.yml` · NetMentor Web API (API Key, Rate Limiting, CORS).

---

## Comandos útiles
| Comando | Para qué |
|---|---|
| `dotnet build` | Compilar todo |
| `dotnet run --project src/Musa.Api` | Ejecutar la API |
| `dotnet watch --project src/Musa.Api` | Ejecutar y recargar al guardar |
| `dotnet test` | Ejecutar los tests |
| `dotnet sln list` | Ver los proyectos de la solución |
| `dotnet list src/Musa.Api reference` | Ver las referencias de un proyecto |
| `dotnet list package` | Ver los paquetes NuGet |

---

## Referencias
Proyectos clonados en tu máquina, en `~/Documents/workspace/NET/`:

| Proyecto | .NET | Lo mejor para aprender | Cuidado con |
|---|---|---|---|
| `ferventurart/univo-clean-architecture` | 3.1 / 5 | Repositorio genérico + Specification | Muy antiguo; Razor Pages, no API |
| `ferventurart/EasyPOS` | 7 | MediatR + ErrorOr, `ApiController` que traduce errores, primeros tests | Usa `IApplicationDbContext`, el patrón criticado por NetMentor |
| `ferventurart/SmartPOS` ⭐ | 7 | Dominio rico, `Result`/`Error`, IDs tipados, Unit of Work, Dapper, Outbox, JWT | Mucha infraestructura; .NET 7 sin soporte |
| `ferventurart/VerticalSliceArchitecture` | 9 | `Directory.Build.props`, versiones centralizadas, Docker | Incompleto; **no** es Clean (es la alternativa) |
| `jasontaylordev/CleanArchitecture` ⭐ | 10 / 11 | Lo más actual: Minimal APIs, interceptores, ProblemDetails, ADRs, tests contra base real | Sin repositorios (ADR-001); MediatR y AutoMapper con licencia por confirmar |

**Lectura:** [NetMentor · Clean Architecture: explicación y opinión](https://www.netmentor.es/entrada/clean-architecture). Resumen: úsala cuando hay dominio rico; para CRUD puro es sobreingeniería. Por eso Musa la adopta **gradualmente**.

Ruta completa de estudio: [`../ruta_estudio_dotnet.md`](../ruta_estudio_dotnet.md).
