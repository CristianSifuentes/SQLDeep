# Decisiones de arquitectura · API de Musa

Registro de decisiones al estilo de los **ADR** (*Architecture Decision Records*) de `jasontaylordev/CleanArchitecture` (`docs/decisions/`). Cada decisión dice qué se eligió, qué alternativas había y **cuándo revisarla**.

> Cuando cambies una decisión, no borres la anterior: márcala como **Reemplazada** y agrega la nueva. Así queda el historial de por qué el proyecto es como es.

| # | Decisión | Estado | Fase |
|---|---|---|---|
| D1 | Clean Architecture, adoptada gradualmente | Aceptada | 1 |
| D2 | Repositorio, no DbContext directo en Application | Aceptada (revisar en fase 3) | 1 |
| D3 | Servicio → handlers propios; MediatR opcional | Aceptada | 1 → 3 |
| D4 | Errores: enum → `Result` | Aceptada | 1 → 4 |
| D5 | Controllers, no Minimal APIs | Aceptada | 1 |
| D6 | La base manda: sin migraciones al inicio | Aceptada | 1 |
| D7 | Configuración común y versiones centralizadas | Aceptada | 1 |
| D8 | SQL puro o Dapper para reportes | Propuesta | 7 |
| D9 | Arquitectura celular: Kay entre células, Clean dentro | Aceptada | 1 (estructura) · 6 (membranas) |
| D10 | Lecturas: Application conoce EF Core (`IQueryable`), no SQL Server | Aceptada (revisa D2 para lecturas) | 7 |
| D11 | El ribosoma: CRUD genérico para las células procariotas | Aceptada | 6 |
| D12 | Pedido entre dos células: saga con compensación, no una transacción compartida | Aceptada | 6 |
| D13 | Tres estrategias de lectura: Traducida, Híbrida, Nativa | Aceptada (resuelve D8) | 7 |

---

## D1. Clean Architecture, adoptada gradualmente
**Contexto:** es la arquitectura más usada en APIs .NET empresariales y la que tienen 4 de los 5 proyectos de referencia. Pero NetMentor advierte que para un CRUD es sobreingeniería: demasiadas capas e interfaces antes de tener lógica de negocio.

**Decisión:** usar las 4 capas desde el inicio **dentro de la célula Catálogo** (`Musa.Catalogo.Domain`, `.Application`, `.Infrastructure` + `Musa.Api`; ver D9), pero agregar las técnicas avanzadas **solo cuando una fase las necesite**: CQRS en la 3, Result en la 4, dominio rico en la 5, eventos en la 6.

**Alternativa:** Vertical Slice (`ferventurart/VerticalSliceArchitecture`): un solo proyecto organizado por funcionalidad. Es más simple, pero se aprende menos de lo que piden las empresas.

**Revisar si:** Musa se queda en CRUD sin reglas de negocio. En ese caso, Vertical Slice es mejor opción.

## D2. Repositorio o DbContext directo
**Contexto:** es el gran debate entre las referencias.

| Postura | Quién | Argumento |
|---|---|---|
| **Repositorio** (`ICategoriaRepository` en Application) | SmartPOS, univo, esta guía | Application no conoce EF Core; los handlers se prueban con mocks |
| **DbContext directo** (`IApplicationDbContext` con `DbSet<T>`) | jasontaylor (ADR-001), EasyPOS | El repositorio solo **esconde** EF (`GetByIdWithItems()` es EF disfrazado); cambiar de ORM casi nunca pasa (YAGNI); se prueba contra una base real |

NetMentor critica la segunda: Application termina dependiendo de Entity Framework.

**Decisión:** **repositorio** en la fase 1, porque obliga a entender la inversión de dependencias (interfaz adentro, implementación afuera).

**Revisar en la fase 3:** si las consultas empiezan a necesitar métodos como `ObtenerConCategoriaYStock()`, prueba el enfoque de jasontaylor **solo para las consultas** (lecturas) y mantén los repositorios para los comandos (escrituras).

## D3. Servicio, handlers o MediatR
**Contexto:** casi todas las referencias usan **MediatR** (un comando y su handler, despachados con `ISender.Send`). Desde 2025, MediatR (v13+) y AutoMapper (v15+) cambiaron su licencia para uso comercial. ⚠️ **Por confirmar** en su sitio oficial antes de usarlos fuera de un proyecto de estudio.

**Decisión:**
- **Fase 1:** un `CategoriaService` con 5 métodos. Es simple y fácil de seguir.
- **Fase 3:** un handler por caso de uso, **inyectado directo** en el controlador (`CrearCategoriaHandler handler`). Sin librería.
- **Opcional:** MediatR o una interfaz propia `ICommandHandler<TCommand, TResult>` (como SmartPOS) cuando quieras *pipeline behaviors* (validación, logging) aplicados a todos los handlers.

**Por qué no MediatR desde el inicio:** esconde quién llama a quién (`Send(command)` no te dice qué handler corre). Primero hay que entender el flujo directo.

## D4. Cómo se comunican los errores
| Opción | Quién | Ejemplo |
|---|---|---|
| Excepciones + manejador global | jasontaylor | `throw new NotFoundException()` → `ProblemDetailsExceptionHandler` → 404 |
| `ErrorOr<T>` (librería) | EasyPOS | `return Errors.Customer.PhoneNumberWithBadFormat;` |
| `Result<T>` propio | SmartPOS | `return Result.Failure<Guid>(CategoryErrors.NotFound);` |

**Decisión:**
- **Fase 1:** enum `ResultadoEliminar` y `null`/`bool`. Suficiente para 5 métodos.
- **Fase 4:** `Result<T>` propio, inspirado en SmartPOS. Sin librería: son ~40 líneas que conviene entender.
- **Siempre:** excepciones solo para lo **inesperado** (base caída, bug), con `AddProblemDetails()` + `UseExceptionHandler()`.

## D5. Controllers, no Minimal APIs
**Contexto:** la plantilla `webapi` de .NET 11 crea Minimal APIs por defecto; jasontaylor y VerticalSlice usan Minimal APIs; SmartPOS y EasyPOS usan controllers.

**Decisión:** **controllers** (`--use-controllers`). Son más explícitos para aprender (atributos `[HttpGet]`, `[Route]`, `CreatedAtAction`) y son los más comunes en proyectos existentes.

**Revisar:** después de la fase 4, crea un endpoint con Minimal APIs siguiendo `jasontaylor/src/Web/Endpoints/TodoLists.cs` (`IEndpointGroup`) y compara.

## D6. La base manda: sin migraciones al inicio
**Contexto:** la base `Musa` ya existe. La creaste con `sqlserver/01_crear_tablas.sql` y la cargaste con los CSV. Las referencias usan **Code First con migraciones** (EF crea la base).

**Decisión:** **Database First manual**: entidades y `IEntityTypeConfiguration` escritas a mano para mapear las tablas existentes. **No** se ejecuta `dotnet ef migrations` ni `database update`. La fuente de verdad del esquema siguen siendo tus scripts SQL.

**Por qué:** mantiene el vínculo con todo lo que practicaste en SQL y evita que EF modifique la base.

**Revisar si:** agregas tablas nuevas (por ejemplo, `Galerias` o auditoría en la fase 6). En ese momento, decide entre escribir el script SQL o adoptar migraciones.

## D7. Configuración común y versiones centralizadas
**Decisión:** `Directory.Build.props` (framework, nullable, `TreatWarningsAsErrors`) y `Directory.Packages.props` (todas las versiones NuGet en un archivo), como VerticalSlice y jasontaylor.

**Consecuencia:** la plantilla `webapi` trae `Microsoft.AspNetCore.OpenApi` con versión en el `.csproj`. Hay que moverla a mano (error `NU1008`); la guía lo explica en el paso 5.

## D8. SQL puro o Dapper para reportes (propuesta)
**Contexto:** las consultas de reporte (CTE recursivas, funciones de ventana, PIVOT) son más claras en SQL que en LINQ. SmartPOS usa EF para escribir y **Dapper** para leer.

**Propuesta para la fase 7:** empezar con `Database.SqlQuery<T>` de EF Core (sin paquete nuevo). Pasar a Dapper solo si hace falta mapear resultados complejos o mejorar el rendimiento.

## D9. Arquitectura celular: Kay entre células, Clean dentro
**Contexto:** para escalar más allá de un CRUD hay dos extremos: un monolito con todo mezclado, o microservicios desde el día 1. Alan Kay propone pensar los objetos como **células** que solo se comunican por mensajes. Clean Architecture propone cómo organizar una parte **por dentro** para proteger sus reglas.

**Decisión:** usar **las dos**, cada una en su nivel:
- **Entre células (Kay):** Musa es un **monolito modular**. Cada área de negocio es una célula en `src/Modules/<Celula>/`. Las células se hablan solo por su **membrana** (`Musa.<Celula>.Contracts`): **señales directas** (consultas y comandos) y **hormonas** (eventos de integración por un bus).
- **Dentro de cada célula (Clean):** las células con dominio rico son **eucariotas**: `Domain`, `Application` e `Infrastructure`, con la regla de dependencia hacia el dominio. Las simples son **procariotas**: un proyecto.
- **Los eventos se separan:** los de **dominio** (`PedidoRealizado`) no salen de la célula; Application los **traduce** a eventos de **integración** (`PedidoCreado`) al cruzar la membrana.
- **Código compartido mínimo:** `Musa.SharedKernel` (`Result`, `Error`, `Entidad`) y `Musa.Messaging` (bus).
- **Desde la fase 1**, los proyectos ya se nombran como célula (`Musa.Catalogo.Domain`…), para que la fase 6 solo **agregue** células y membranas, sin renombrar nada.

Detalle completo: [`arquitectura-celular.md`](arquitectura-celular.md). Prototipo que corre: [`../prototipo-celular/`](../prototipo-celular/).

**Alternativas descartadas:**
- **Microservicios desde el inicio:** red, despliegue y consistencia eventual antes de tener negocio.
- **Clean Architecture única para todo el sistema** (4 proyectos globales `Musa.Domain`…): mezcla reglas de todas las áreas en un solo Domain y obliga a poner capas incluso en Notificaciones. Es la crítica de NetMentor.
- **Solo Vertical Slice:** simple, pero deja sin proteger el dominio rico de Ventas e Inventario.

**Consecuencias:**
- Una célula puede extraerse a microservicio (**mitosis**) sin tocar las demás, porque solo dependen de su `Contracts`.
- Hay más proyectos (4–5 por célula eucariota). Se acepta: cada uno tiene una responsabilidad clara.
- Hay que respetar las 6 leyes del organismo; conviene vigilarlas con tests de arquitectura (fase 8).
- La base actual comparte un esquema con FK cruzadas. Se acepta por ahora; la separación por esquemas es la etapa 3.

**Revisar si:** Musa se queda con una sola área de negocio. En ese caso, basta la etapa unicelular.

## D10. Lecturas: Application conoce EF Core, no SQL Server
**Contexto:** D2 esconde el `DbContext` detrás de repositorios. Para LEER, eso obliga a escribir un método de repositorio por cada consulta (y hay 89 ejercicios de lectura).

**Decisión:** la célula Consultas expone un puerto `IMusaLectura` con las 9 tablas como `IQueryable<T>`. `Musa.Consultas.Application` referencia `Microsoft.EntityFrameworkCore` (para `ToListAsync`, `ToQueryString`), pero **no** el proveedor de SQL Server. Lo que solo sabe hacer SQL Server (por ejemplo `DATEDIFF`) se **declara** en Application (`FuncionesSql`) y se **traduce** en Infrastructure (`HasDbFunction`).

**Alternativas descartadas:** un repositorio por consulta (89 métodos que solo pasan parámetros); `EF.Functions` en Application (ata Application a SQL Server).

**Revisar si:** hubiera que leer de otra fuente que no sea EF (por ejemplo, una réplica con Dapper).

## D11. El ribosoma: CRUD genérico para las células procariotas
**Contexto:** 6 de las 9 tablas (`Paises`, `Sucursales`, `Empleados`, `TiposCliente`, `Clientes`, `Categorias`) no tienen reglas de negocio ricas. Escribir controlador, servicio, repositorio y DTO para cada una es ceremonia.

**Decisión:** `Musa.Ribosoma` lee el **modelo de EF** de una entidad (su «ARN mensajero»: columnas, clave, nulos, largos, conversiones) y sintetiza 6 endpoints: esquema, listar (con búsqueda, orden y paginación **keyset**), obtener, alta, cambio y baja. Las reglas propias van en `IValidable`, y la base es la última defensa (FK, UNIQUE, CHECK → `SistemaInmune` → 400/409). Las tablas con ADN (`Productos`, `Pedidos`) usan el ribosoma **solo para leer**; sus cambios pasan por los casos de uso del dominio.

**Alternativas descartadas:** CRUD a mano por tabla (repetición); exponer `DbSet` por OData (sin control de qué se puede escribir); scaffolding (genera código que después hay que mantener).

**Consecuencias:** agregar una tabla simple cuesta una clase, un `DbContext` y una línea `MapRibosoma`. El escritorio la dibuja sola a partir de `/_esquema`.

**Revisar si:** una tabla procariota gana reglas propias. Entonces se vuelve eucariota y deja el ribosoma.

## D12. Pedido entre dos células: saga con compensación
**Contexto:** el ejercicio 70 registra un pedido y descuenta el stock **en una transacción**. Pero `Productos` es de Catálogo y `Pedidos` de Ventas: una transacción compartida acoplaría las dos células (y sería imposible el día que se separen).

**Decisión:** una **saga** de dos pasos. (1) Ventas le pide a Catálogo, por su membrana, `ReservarAsync`: Catálogo descuenta **todas o ninguna** de las líneas en su propia transacción, con un `UPDATE … WHERE Stock >= @n` por línea, en orden de `ProductoID` para evitar deadlocks (ejercicios 72 y 95). (2) Ventas guarda el pedido. Si el paso 2 falla (por ejemplo, una FK), Ventas manda la **compensación** `LiberarAsync` con `CancellationToken.None`, para que corra aunque el cliente haya cortado la conexión.

**Alternativas descartadas:** `TransactionScope` sobre dos `DbContext` (acopla y no sobrevive a la mitosis); un trigger (ejercicio 73: esconde la regla en la base); leer el stock y restarlo después (sobreventa con concurrencia: la prueba de los 20 compradores lo detecta).

**Revisar si:** las células pasan a procesos separados. Entonces la compensación tiene que viajar por un bus durable con *outbox* (etapa 3).

## D13. Tres estrategias de lectura
**Contexto:** D8 proponía SQL puro para los reportes. Al traducir los 89 ejercicios de lectura apareció un punto intermedio.

**Decisión:** cada ejercicio declara su estrategia. **Traducida:** todo el LINQ se vuelve un SELECT; es la estrategia por defecto (66 ejercicios). **Híbrida** (22): SQL filtra, une y agrupa y devuelve pocas filas; C# termina con lo que EF no traduce (RANK, NTILE, LAG, LEAD, ventanas móviles, ROLLUP, percentiles), con los operadores de `Ventana.cs` y la semántica de `ComoSql.cs`. **Nativa** (1, el 87): `SqlQuery<T>` con `FormattableString` (siempre parametrizado) cuando SQL lo expresa mejor (`PERCENTILE_CONT`, `UPDATE … OUTPUT`).

**Consecuencias:** la función de aptitud es una prueba por ejercicio que compara las filas contra el T-SQL oficial en la misma base. Si alguien «optimiza» una consulta y cambia el resultado, la prueba falla.

**Revisar si:** EF Core empieza a traducir funciones de ventana: varias híbridas pasarían a traducidas.

