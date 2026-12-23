# Musa · organismo celular: Kay entre células, Clean dentro

Un monolito modular en .NET 11 que **lee, manipula y analiza las 9 tablas** de la base Musa (el contenedor `musa-sqlserver`), organizado con las tres analogías de Alan Kay:

| Analogía de Kay | En el código | Dónde |
|---|---|---|
| **Células que solo se hablan por mensajes** (biología, Smalltalk) | Cada área de negocio es una célula dueña de sus tablas. Se hablan por su **membrana** (`*.Contracts`) y por **hormonas** (eventos en un bus). Si una célula enferma, el organismo sigue. | `src/Modules/*`, `src/BuildingBlocks/Musa.Messaging` |
| **El escritorio** (Xerox PARC: ventanas como hojas, manipulación directa) | Una página sin frameworks: una ventana por tabla, que se arrastra y se edita en el lugar. | `src/Musa.Api/wwwroot/index.html` → `http://localhost:5162/` |
| **El Dynabook** (la computadora como un cuaderno para pensar) | Los 100 ejercicios de `sqlserver/` se pueden **correr** y comparar: el T-SQL oficial, el SQL que salió de verdad, el tiempo y las filas. | `Musa.Consultas.Application/Ejercicios`, ventana «Dynabook» |

Lo explica [`../docs/arquitectura-celular.md`](../docs/arquitectura-celular.md), y las decisiones D9 a D13 están en [`../docs/decisiones.md`](../docs/decisiones.md).

![El recorrido end-to-end por el escritorio](imgs/flujo-escritorio.png)

*El recorrido end-to-end por el escritorio. Fuente editable: [`imgs/flujo-escritorio.html`](imgs/flujo-escritorio.html).*

## Las células y sus tablas

| Célula | Tipo | Dueña de | Cómo escribe | Libera (hormonas) |
|---|---|---|---|---|
| **Organización** | procariota (1 proyecto) | `Paises`, `Sucursales`, `Empleados` | el **ribosoma** (CRUD generado desde el modelo de EF) | `CelulaModificada` |
| **Clientes** | procariota | `TiposCliente`, `Clientes` | el ribosoma | `CelulaModificada` |
| **Catálogo** | eucariota (Contracts, Domain, Application, Infrastructure) | `Categorias`, `Productos` | categorías: ribosoma · obras: **casos de uso** del dominio (`Obra`, `Precio`) | `PrecioActualizado`, `StockAgotado`, `ObraCatalogada` |
| **Ventas** | eucariota | `Pedidos`, `DetallePedidos` | casos de uso: saga crear pedido, máquina de estados, mantenimiento | `PedidoCreado`, `PedidoEstadoCambiado` |
| **Notificaciones** | procariota | — | solo reacciona: recibos, avisos, reposición, **auditoría de precios** | — |
| **Consultas** | lectura | las 9, **solo lectura** | nunca escribe (`SaveChanges` lanza) | — |

Bloques compartidos: `Musa.SharedKernel` (`Result`, `Error`, `Entidad`), `Musa.Messaging` (bus + microscopio), `Musa.Persistencia` (convenciones, electrocardiograma, sistema inmune) y `Musa.Ribosoma` (CRUD genérico).

## Correrlo
```bash
cd api/prototipo-celular
export MUSA_CONN="Server=localhost,1433;Database=Musa;User Id=sa;Password=<tu contraseña>;TrustServerCertificate=True"
dotnet run --project src/Musa.Api            # http://localhost:5162/ → el escritorio · /swagger → Swagger
dotnet test                                   # 211 pruebas (las que tocan la base se saltan sin MUSA_CONN)
```
- **Sin `MUSA_CONN`**, el organismo igual arranca: Catálogo y Ventas usan adaptadores **en memoria** (las obras 1, 21 y 29) y lo que necesita la base responde **503** con un mensaje claro.
- Las pruebas que escriben en la base **la dejan como estaba**: borran lo que crean y vuelven a poner los `IDENTITY` en su lugar.
- Enlaces directos del escritorio: `/#dynabook-43`, `/#obras`, `/#pedidos`, `/#microscopio`, `/#signos`, `/#experimentos`.

## Qué probar (en el escritorio o con curl)
```bash
B=http://localhost:5162/api; J='Content-Type: application/json'
# Ribosoma: CRUD de cualquier tabla, con keyset y validaciones
curl "$B/clientes/clientes?buscar=Vargas&orden=-apellido&tamano=5"          # siguiente: un cursor opaco (Base64Url)
curl -X POST $B/organizacion/paises -H "$J" -d '{"codigoPais":"AR","nombrePais":"X","continente":"América"}'   # 409 Base.Duplicado
curl -X DELETE $B/organizacion/paises/1                                     # 409 Base.EnUso (la FK lo impide)
# Saga del pedido (ejercicios 70 y 72): Catálogo reserva atómico, Ventas guarda, y si algo falla se compensa
curl -X POST $B/pedidos -H "$J" -d '{"clienteId":7,"sucursalId":8,"empleadoId":8,"lineas":[{"productoId":21,"cantidad":2},{"productoId":23,"cantidad":3}]}'
curl -X POST $B/pedidos -H "$J" -d '{"clienteId":7,"sucursalId":8,"empleadoId":8,"lineas":[{"productoId":21,"cantidad":1},{"productoId":14,"cantidad":999}]}'  # 409, y la 21 NO se descontó
curl -X POST $B/pedidos/201/enviar ; curl -X POST $B/pedidos/201/cancelar    # cancelar devuelve el stock
# Ejercicio 95 en vivo: 20 compradores a la vez, nunca hay sobreventa (y al final se devuelve todo)
curl -X POST "$B/organismo/experimentos/concurrencia?productoId=14&compradores=20"
# Dynabook: cualquier ejercicio de lectura, con el SQL real que salió
curl $B/consultas/ejercicios/43       # híbrida: SQL agrupa, C# calcula DENSE_RANK
curl $B/consultas/ejercicios/87       # nativa: PERCENTILE_CONT con SqlQuery parametrizado
curl -N $B/organismo/hormonas         # el microscopio (Server-Sent Events); en otra terminal cambia un precio
```

## Los 100 ejercicios de `sqlserver/`, resueltos en C#

| Ejercicios | Dónde | Cómo |
|---|---|---|
| 1–69, 79–94, 96–100 (**89 lecturas**) | `Musa.Consultas.Application/Ejercicios/Nivel*.cs` | Cada uno es un `Ejercicio` con su T-SQL oficial y una **estrategia**: **Traducida** (todo el LINQ se vuelve un SELECT), **Híbrida** (SQL agrupa y devuelve pocas filas; C# termina con lo que EF no traduce: RANK, NTILE, LAG, LEAD, ROLLUP, percentiles) o **Nativa** (`SqlQuery` con `FormattableString`). **Una prueba por ejercicio compara las filas contra el T-SQL oficial** en la misma base. |
| 70–78, 89 (parte 2), 95, 99 (**escriben**) | casos de uso de Catálogo y Ventas | `GET /api/organismo/experimentos` (o la ventana «Experimentos») dice qué endpoint resuelve cada uno y por qué. |

Dos ejercicios cambiaron el T-SQL oficial a propósito, y queda explicado en el código: el **40** y el **83** desempatan por `ClienteID` (un `TOP` o un `NTILE` con empates no es determinista: dos corridas pueden traer filas distintas). Los que crean objetos (61–65, 97, 98 y 100) se comparan con su versión **en línea**, para no modificar la base.

## C# avanzado: dónde está cada concepto

| Concepto | Archivo |
|---|---|
| `Span<T>`, `stackalloc`, `ArrayPool`, `Base64Url`, `Utf8Formatter` | `BuildingBlocks/Musa.Ribosoma/Cursor.cs` · `Span<int>` en el ejercicio 84 |
| `ref struct` sobre `ReadOnlySpan<char>` (no cruza un `await`) | `Catalogo.Application/ImportarCatalogo.cs` (`LectorCsv`) |
| `Utf8JsonReader`, literales `"…"u8`, JSON con source generator | `NivelMuyAvanzado.cs` (ejercicio 98) |
| `unsafe`, punteros, `[LibraryImport]`, `NativeLibrary.SetDllImportResolver` | `Musa.Api/Nativo.cs` |
| GC: generaciones, LOH, POH, pausas; `new` contra `ArrayPool` | `Musa.Api/EndpointsOrganismo.cs` (signos vitales, experimento de memoria) |
| Árboles de expresión armados en ejecución, `MakeGenericMethod`, parámetros contra literales | `Musa.Ribosoma/ArnMensajero.cs` (`ConsultaDinamica`) |
| Compilar un delegado en lugar de `MethodInfo.Invoke` | `Musa.Messaging/BusEnMemoria.cs` |
| Covarianza (`IQueryable<out T>`, `IReadOnlyList<out T>`) y contravarianza (`IReceptor<in T>`) | `Ejercicio.cs` (`Catalogar.Hibrida`), `Mensajes.cs` |
| Miembros estáticos abstractos (`IParsable<T>`) | `ArnMensajero.cs` (`Parsear<T>`) |
| Caché por tipo con estáticos genéricos, `LazyInitializer` | `ArnMensajero<TEntidad>` |
| `[GeneratedRegex]`, `FrozenDictionary`, `OrderedDictionary<K,V>`, `System.Threading.Lock` | `SistemaInmune.cs`, `Biblioteca.cs`, ejercicio 90, `ObraRepositoryEnMemoria.cs` |
| Iteradores (`yield`), iteradores asíncronos, `[EnumeratorCancellation]` | `Ventanas/Ventana.cs`, `Microscopio.MirarAsync` |
| `AsyncLocal<T>` (el contexto que viaja con el `await`), `ValueTask` | `Musa.Persistencia/Electrocardiograma.cs` |
| `Channel<T>` acotado con `DropOldest`, `SemaphoreSlim` como mamparo, `Interlocked`, `ref` condicional | `BusEnMemoria.cs`, experimento de concurrencia |
| Pattern matching: tuplas, relacionales, de propiedad y de lista; records; `with` | `Pedido.Avanzar`, `NivelExperto.Diagnosticar`, `SegmentoRfmDe`, `Obra.PuedeReservar` |
| `IEnumerable` contra `IQueryable`, ejecución diferida, `HasDbFunction`, `TagWith`, `ToQueryString` | `Conceptos/ConceptosAvanzados.cs`, `ComoSql.cs`, `MusaDbContext.cs` |
| Saga con compensación, `CancellationToken.None` a propósito, estrategia de reintentos con transacción | `Ventas.Application/CrearPedido.cs`, `ObraRepositoryEf.cs` |

---

## La primera versión, paso a paso (13 proyectos, dotnet CLI)
Así nació el prototipo, antes de crecer al organismo completo: Catálogo y Ventas en memoria y Notificaciones. Sigue siendo el mejor camino para escribirlo a mano desde cero; después compara tu versión con el código actual.
Para replicarlo desde cero en una carpeta vacía, por ejemplo `~/practica/MusaCelular`. Estos comandos se ejecutaron tal cual y producen exactamente las mismas referencias que este prototipo.

> Marca `[x]` al terminar cada paso. Después de cada bloque de referencias, `dotnet build` debe decir "Compilación correcta".

### Parte A · Estructura (solo CLI)

- [ ] **Paso 1 · Solución y configuración común**
```bash
dotnet new gitignore
dotnet new sln -n MusaCelular          # crea MusaCelular.slnx
dotnet new buildprops                  # crea Directory.Build.props (vacío)
```
Copia en `Directory.Build.props` el contenido del de este prototipo: `net11.0`, `Nullable`, `ImplicitUsings` y `TreatWarningsAsErrors`.

- [ ] **Paso 2 · Código genético y torrente sanguíneo** (building blocks compartidos)
```bash
dotnet new classlib -n Musa.SharedKernel -o src/BuildingBlocks/Musa.SharedKernel
dotnet new classlib -n Musa.Messaging    -o src/BuildingBlocks/Musa.Messaging
```

- [ ] **Paso 3 · Célula eucariota Catálogo** (membrana + 3 capas Clean)
```bash
dotnet new classlib -n Musa.Catalogo.Contracts      -o src/Modules/Catalogo/Musa.Catalogo.Contracts
dotnet new classlib -n Musa.Catalogo.Domain         -o src/Modules/Catalogo/Musa.Catalogo.Domain
dotnet new classlib -n Musa.Catalogo.Application    -o src/Modules/Catalogo/Musa.Catalogo.Application
dotnet new classlib -n Musa.Catalogo.Infrastructure -o src/Modules/Catalogo/Musa.Catalogo.Infrastructure
```

- [ ] **Paso 4 · Célula eucariota Ventas** (misma forma)
```bash
dotnet new classlib -n Musa.Ventas.Contracts      -o src/Modules/Ventas/Musa.Ventas.Contracts
dotnet new classlib -n Musa.Ventas.Domain         -o src/Modules/Ventas/Musa.Ventas.Domain
dotnet new classlib -n Musa.Ventas.Application    -o src/Modules/Ventas/Musa.Ventas.Application
dotnet new classlib -n Musa.Ventas.Infrastructure -o src/Modules/Ventas/Musa.Ventas.Infrastructure
```

- [ ] **Paso 5 · Célula procariota Notificaciones y el organismo**
```bash
dotnet new classlib -n Musa.Notificaciones -o src/Modules/Notificaciones/Musa.Notificaciones
dotnet new web      -n Musa.Api            -o src/Musa.Api       # "web" = API vacía (Minimal API)
```

- [ ] **Paso 6 · Agregar todo a la solución**
```bash
dotnet sln add src/BuildingBlocks/Musa.SharedKernel src/BuildingBlocks/Musa.Messaging
dotnet sln add src/Modules/Catalogo/Musa.Catalogo.Contracts src/Modules/Catalogo/Musa.Catalogo.Domain src/Modules/Catalogo/Musa.Catalogo.Application src/Modules/Catalogo/Musa.Catalogo.Infrastructure
dotnet sln add src/Modules/Ventas/Musa.Ventas.Contracts src/Modules/Ventas/Musa.Ventas.Domain src/Modules/Ventas/Musa.Ventas.Application src/Modules/Ventas/Musa.Ventas.Infrastructure
dotnet sln add src/Modules/Notificaciones/Musa.Notificaciones src/Musa.Api
```
`dotnet sln list` debe mostrar **13 proyectos**.

- [ ] **Paso 7 · Referencias de los building blocks**
```bash
dotnet add src/BuildingBlocks/Musa.Messaging reference src/BuildingBlocks/Musa.SharedKernel
```

- [ ] **Paso 8 · Referencias DENTRO de Catálogo** (Clean: todo apunta hacia el dominio)
```bash
dotnet add src/Modules/Catalogo/Musa.Catalogo.Contracts      reference src/BuildingBlocks/Musa.SharedKernel src/BuildingBlocks/Musa.Messaging
dotnet add src/Modules/Catalogo/Musa.Catalogo.Domain         reference src/BuildingBlocks/Musa.SharedKernel
dotnet add src/Modules/Catalogo/Musa.Catalogo.Application    reference src/Modules/Catalogo/Musa.Catalogo.Domain src/Modules/Catalogo/Musa.Catalogo.Contracts
dotnet add src/Modules/Catalogo/Musa.Catalogo.Infrastructure reference src/Modules/Catalogo/Musa.Catalogo.Application
```

- [ ] **Paso 9 · Referencias DENTRO de Ventas** (Clean)
```bash
dotnet add src/Modules/Ventas/Musa.Ventas.Contracts      reference src/BuildingBlocks/Musa.SharedKernel src/BuildingBlocks/Musa.Messaging
dotnet add src/Modules/Ventas/Musa.Ventas.Domain         reference src/BuildingBlocks/Musa.SharedKernel
dotnet add src/Modules/Ventas/Musa.Ventas.Application    reference src/Modules/Ventas/Musa.Ventas.Domain src/Modules/Ventas/Musa.Ventas.Contracts
dotnet add src/Modules/Ventas/Musa.Ventas.Infrastructure reference src/Modules/Ventas/Musa.Ventas.Application
```

- [ ] **Paso 10 · Referencias ENTRE células** (Kay: solo membranas)
```bash
dotnet add src/Modules/Ventas/Musa.Ventas.Application     reference src/Modules/Catalogo/Musa.Catalogo.Contracts
dotnet add src/Modules/Notificaciones/Musa.Notificaciones reference src/Modules/Ventas/Musa.Ventas.Contracts
```
> 🧠 **Prueba de entendimiento:** ¿por qué Ventas referencia `Catalogo.Contracts` y no `Catalogo.Application`? ¿Y por qué Notificaciones solo necesita `Ventas.Contracts`?

- [ ] **Paso 11 · El organismo conoce cada célula por su Infrastructure** (composition root)
```bash
dotnet add src/Musa.Api reference src/Modules/Catalogo/Musa.Catalogo.Infrastructure src/Modules/Ventas/Musa.Ventas.Infrastructure src/Modules/Notificaciones/Musa.Notificaciones
```
`Infrastructure` trae `Application`, `Domain` y `Contracts` de forma transitiva, así que `Musa.Api` puede registrar la célula completa con `AddCatalogoModule()`.

- [ ] **Paso 12 · Borrar los archivos de ejemplo**
```bash
find src -name Class1.cs -delete
dotnet build                           # "Compilación correcta"
```

- [ ] **Paso 13 · Paquetes para probar con Swagger** (solo en el organismo)
```bash
dotnet add src/Musa.Api package Microsoft.AspNetCore.OpenApi
dotnet add src/Musa.Api package Swashbuckle.AspNetCore.SwaggerUI
```
En `src/Musa.Api/Properties/launchSettings.json`, agrega `"launchUrl": "swagger"` a los perfiles `http` y `https`.

**Mapa de referencias resultante** (verifícalo con `dotnet list src/<proyecto> reference`):

| Proyecto | Referencia a | Regla |
|---|---|---|
| `Musa.Messaging` | SharedKernel | — |
| `Musa.Catalogo.Contracts` / `Musa.Ventas.Contracts` | SharedKernel, Messaging | Membrana |
| `Musa.Catalogo.Domain` / `Musa.Ventas.Domain` | SharedKernel | Clean: el ADN no conoce capas |
| `Musa.Catalogo.Application` | Catalogo.Domain, Catalogo.Contracts | Clean |
| `Musa.Ventas.Application` | Ventas.Domain, Ventas.Contracts, **Catalogo.Contracts** | Clean + **Kay** |
| `Musa.*.Infrastructure` | su Application | Clean |
| `Musa.Notificaciones` | **Ventas.Contracts** | **Kay** |
| `Musa.Api` | Catalogo.Infrastructure, Ventas.Infrastructure, Notificaciones | Composition root |

### Parte B · Código (de adentro hacia afuera)
Escribe los archivos en este orden. Cada uno compila solo con lo anterior. Si te trabas, compara con el archivo de este prototipo.

| # | Archivo | Qué contiene | Idea de |
|---|---|---|---|
| 1 | `BuildingBlocks/Musa.SharedKernel/Error.cs` | `TipoError`, `record Error` con fábricas `Validacion`, `NoEncontrado`, `Conflicto` | SmartPOS `Error` |
| 2 | `BuildingBlocks/Musa.SharedKernel/Result.cs` | `Result` y `Result<T>` con conversiones implícitas desde `T` y desde `Error` | SmartPOS `Result` |
| 3 | `BuildingBlocks/Musa.SharedKernel/Entidad.cs` | `IEventoDominio` y la clase base `Entidad` con su lista de eventos | jasontaylor `BaseEntity` |
| 4 | `BuildingBlocks/Musa.Messaging/Mensajes.cs` | `IEventoIntegracion`, `IReceptor<T>`, `IBusEventos` | Kay: hormona, receptor, torrente |
| 5 | `BuildingBlocks/Musa.Messaging/BusEnMemoria.cs` | Bus con `Channel` + `BackgroundService` que reparte a los receptores; `AddBusEnMemoria()` | NetMentor Avanzada 23 |
| 6 | `Catalogo/Musa.Catalogo.Contracts/ICatalogoApi.cs` | Membrana: `ICatalogoApi` + DTO `ObraEnVenta` | Kay |
| 7 | `Catalogo/Musa.Catalogo.Domain/Precio.cs` | Value object: `Precio.Crear()` falla si es negativo | SmartPOS `Money` |
| 8 | `Catalogo/Musa.Catalogo.Domain/Obra.cs` | Entidad rica `Obra.Crear()`, `Retirar()` + `CatalogoErrores` | SmartPOS `Product` |
| 9 | `Catalogo/Musa.Catalogo.Application/CatalogoApi.cs` | `IObraRepository` (puerto) + `CatalogoApi` **internal** que implementa la membrana + `AddCatalogoApplication()` | Clean + D2 |
| 10 | `Catalogo/Musa.Catalogo.Infrastructure/ObraRepositoryEnMemoria.cs` | Adaptador con las obras 1, 21 y 29 + `AddCatalogoModule()` | Clean |
| 11 | `Ventas/Musa.Ventas.Contracts/PedidoCreado.cs` | Hormona `PedidoCreado` + `LineaVendida` | Kay |
| 12 | `Ventas/Musa.Ventas.Domain/Pedido.cs` | Agregado `Pedido` (`AgregarLinea`, `Confirmar`), `LineaPedido`, evento de dominio `PedidoRealizado`, `VentasErrores` | SmartPOS + jasontaylor |
| 13 | `Ventas/Musa.Ventas.Domain/AssemblyInfo.cs` | `[InternalsVisibleTo("Musa.Ventas.Infrastructure")]` | Proteger el ADN |
| 14 | `Ventas/Musa.Ventas.Application/CrearPedido.cs` | `IPedidoRepository`, `CrearPedidoCommand`, `CrearPedidoHandler` (pide a Catálogo, **traduce** evento → hormona) | jasontaylor + Kay |
| 15 | `Ventas/Musa.Ventas.Infrastructure/PedidoRepositoryEnMemoria.cs` | Repositorio que asigna IDs desde 201 + `AddVentasModule()` | Clean |
| 16 | `Notificaciones/Musa.Notificaciones/NotificacionesModule.cs` | Receptor **internal** de `PedidoCreado` + `AddNotificaciones()` | Kay (procariota) |
| 17 | `Musa.Api/ResultadosHttp.cs` | `Error` → ProblemDetails (400/404/409) | EasyPOS, jasontaylor |
| 18 | `Musa.Api/Program.cs` | Registra bus y células (una línea cada una), OpenAPI + Swagger UI, y los endpoints `GET /api/obras/{id}` y `POST /api/pedidos` con `.WithTags`/`.Produces` | Organismo |

- [ ] `dotnet build` → "Compilación correcta"
- [ ] `dotnet run --project src/Musa.Api` y prueba `GET /api/obras/1` y `POST /api/pedidos` (en la primera versión, el comando solo llevaba `clienteId` y `lineas`)

### Parte C · Cómo agregar una célula nueva (receta)
Cuando quieras sumar Inventario, Galerías o Pagos:
1. **¿Procariota o eucariota?** Si tiene reglas propias que proteger, usa 4 proyectos (pasos 3, 8 y 11). Si solo reacciona a hormonas, usa 1 (paso 5).
2. **Membrana primero:** define en `Contracts` qué se le puede **pedir** y qué hormonas **libera**, antes de escribir el Domain. Es el consejo de Kay: los mensajes antes que las clases.
3. **Referencias entre células solo a `Contracts`** (paso 10).
4. **Una línea en `Program.cs`:** `builder.Services.Add<Celula>Module();`
5. **Comprueba** que no tocaste ninguna otra célula.

---

## Experimentos sugeridos
1. **Agrega una célula procariota** `Musa.Galerias` con un receptor de `PedidoCreado` que registre una comisión del 15%. Comprueba que **no tocaste** Ventas.
2. **Haz fallar un receptor** (lanza una excepción en Notificaciones). El pedido igual responde 201: una célula enferma no mata al organismo.
3. **Rompe la membrana a propósito:** agrega a `Musa.Ventas.Application` una referencia a `Musa.Catalogo.Infrastructure` e intenta usar `ObraRepositoryEnMemoria`. El compilador lo impide porque es `internal`. Luego piensa: ¿qué test de arquitectura detectaría la referencia aunque compilara?
4. **Cambia el ADN sin romper a nadie:** agrega `Descuento` a `Pedido`. Mientras `PedidoCreado` no cambie, Notificaciones no se entera.
5. **Reinicia la API justo después de un pedido.** La hormona en memoria se puede perder. Por eso existe el **outbox** de la etapa 3.
6. **Reemplaza un adaptador:** ✅ hecho en la versión actual. `ObraRepositoryEf` y `PedidoRepositoryEf` usan EF Core contra `musa-sqlserver`, y el adaptador se elige al arrancar según haya o no `MUSA_CONN`. Domain y Application **no cambiaron** de forma.
7. **Agrega una tabla nueva al ribosoma:** una clase, un `DbContext` y una línea `app.MapRibosoma<…>()`. Abre el escritorio: la ventana se dibuja sola desde `/_esquema`.
8. **Rompe la reserva atómica a propósito:** en `ObraRepositoryEf`, lee el stock con un `SELECT` y réstalo después. Corre la prueba `Veinte_compradores_a_la_vez_nunca_compran_mas_de_lo_que_hay`: ahora falla.
