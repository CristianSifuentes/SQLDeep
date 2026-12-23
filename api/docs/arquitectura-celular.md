# Arquitectura celular de Musa: Alan Kay + Clean Architecture

> Alan Kay contó que pensaba en los objetos **como células biológicas**, o como computadoras individuales en una red, que **solo pueden comunicarse mediante mensajes**. Un organismo tiene billones de células y no colapsa: cada una protege su interior, recibe señales por su membrana y decide cómo responder.
>
> Clean Architecture responde otra pregunta: **cómo se organiza una célula por dentro** para que sus reglas no dependan de la base de datos ni de la web.

Musa usa **las dos**: Kay gobierna **entre** células y Clean gobierna **dentro** de cada una. El resultado es un **monolito modular**: un solo proceso, organizado como un organismo, que puede **dividirse (mitosis) en microservicios** el día que una célula lo necesite.

- **Prototipo que compila y corre:** [`../prototipo-celular/`](../prototipo-celular/). Ya es el **organismo completo**: 6 células dueñas de las 9 tablas, los 100 ejercicios de `sqlserver/` y un escritorio web (ver la sección 11).
- **Guía paso a paso:** [`../README.md`](../README.md). Las fases 1–5 construyen la célula Catálogo; desde la fase 6, el organismo es multicelular.
- **Decisión registrada:** [D9 en `decisiones.md`](decisiones.md#d9-arquitectura-celular-kay-entre-células-clean-dentro).

---

## 1. Lo mejor de los dos mundos

### Dos preguntas, dos respuestas
| Pregunta | La responde | Regla | Si la rompes… |
|---|---|---|---|
| ¿Cómo se hablan dos partes del sistema? | **Kay** | Solo por mensajes a la **membrana** (`*.Contracts`) | Ventas lee la tabla de Catálogo → un cambio en Catálogo rompe Ventas |
| ¿Cómo se organiza una parte por dentro? | **Clean** | Las dependencias apuntan **hacia el dominio** | La regla "precio ≥ 0" termina en el controller, repetida y olvidada |
| ¿Qué tan compleja es una parte? | **Biología** | Procariota (simple) o eucariota (con capas), según **su** negocio | Notificaciones con 4 capas: la sobreingeniería que critica NetMentor |

### Las dos reglas de dependencia, juntas
```
        CÉLULA VENTAS (eucariota)                          CÉLULA CATÁLOGO (eucariota)
 ┌────────────────────────────────────┐            ┌────────────────────────────────────┐
 │  Ventas.Infrastructure             │            │  Catalogo.Infrastructure           │
 │        │                           │            │        │                           │
 │        ▼            Clean ▼        │            │        ▼            Clean ▼        │
 │  Ventas.Application ───────────────┼── Kay ───▶ │  Catalogo.Contracts  (MEMBRANA)    │
 │        │        ╲                  │  mensaje   │        ▲                           │
 │        ▼         ▼                 │            │        │ implementa                │
 │  Ventas.Domain   Ventas.Contracts ─┼── 🩸 ──▶   │  Catalogo.Application ─▶ Catalogo.Domain
 │  (ADN)           (MEMBRANA)        │ hormona    │                                    │
 └────────────────────────────────────┘ PedidoCreado└────────────────────────────────────┘
                                             │
                                             ▼
                              NOTIFICACIONES (procariota: 1 proyecto)
```
- **Flechas verticales (Clean):** dentro de cada célula, todo apunta hacia `Domain`.
- **Flecha horizontal (Kay):** una célula solo puede referenciar el `Contracts` de otra. Nunca su Domain, Application ni Infrastructure.

Esto ya es así en el prototipo. Estas son las referencias reales de sus `.csproj`:

| Proyecto | Referencia a |
|---|---|
| `Musa.Catalogo.Domain` | `Musa.SharedKernel` |
| `Musa.Catalogo.Application` | `Musa.Catalogo.Domain`, `Musa.Catalogo.Contracts` |
| `Musa.Catalogo.Infrastructure` | `Musa.Catalogo.Application` |
| `Musa.Ventas.Domain` | `Musa.SharedKernel` |
| `Musa.Ventas.Application` | `Musa.Ventas.Domain`, `Musa.Ventas.Contracts`, **`Musa.Catalogo.Contracts`** ← la única puerta a otra célula |
| `Musa.Ventas.Infrastructure` | `Musa.Ventas.Application` |
| `Musa.Notificaciones` | `Musa.Ventas.Contracts` (para entender la hormona) |

### Dos tipos de señales: intracelular e extracelular
Clean y DDD hablan de **eventos de dominio**; Kay, de **mensajes** entre sistemas. Son distintos y en Musa conviven:

| | Evento de **dominio** (Clean) | Evento de **integración** (Kay: hormona) |
|---|---|---|
| Ejemplo | `PedidoRealizado` | `PedidoCreado` |
| Dónde vive | `Ventas.Domain` | `Ventas.Contracts` (membrana) |
| Quién lo escucha | Solo la misma célula | Cualquier célula con receptor |
| Qué lleva | Puede llevar la entidad (`Pedido`) | Solo datos simples (IDs, montos, líneas) |
| Cuándo cambia | Libremente, es interno | Con cuidado: otras células dependen de él |
| En el prototipo | `pedido.Confirmar()` lo registra | `CrearPedidoHandler.LiberarHormonasAsync` lo traduce y publica |

> 🧬 La traducción en la membrana es la clave: la célula puede cambiar su ADN (el `Pedido`) sin romper a nadie, porque hacia afuera solo sale el `PedidoCreado`.

---

## 2. Dónde vive cada cosa que aprendimos

Cada patrón de los proyectos de referencia tiene un lugar en el organismo:

| Patrón | Lo aprendimos de | Lugar biológico | En el prototipo |
|---|---|---|---|
| Regla de dependencia, 4 capas | jasontaylor, SmartPOS, EasyPOS | Organelos de cada célula eucariota | `Musa.Catalogo.*`, `Musa.Ventas.*` |
| `Result` / `Error` como valores | SmartPOS (`Result.cs`), EasyPOS (`ErrorOr`) | **Código genético universal**: toda célula lo comparte | `Musa.SharedKernel` |
| Entidad con eventos de dominio | jasontaylor `BaseEntity`, SmartPOS `Entity` | Código genético universal | `Musa.SharedKernel/Entidad.cs` |
| Value object con fábrica | SmartPOS `Sku`/`Money`, jasontaylor `Colour` | ADN (núcleo) | `Catalogo.Domain/Precio.cs` |
| Entidad rica: setters privados, `Crear()` | SmartPOS `Product`, EasyPOS `Customer` | ADN | `Obra.Crear(...)`, `Pedido.AgregarLinea(...)` |
| Errores del dominio en un solo lugar | SmartPOS `CategoryErrors` | ADN | `CatalogoErrores`, `VentasErrores` |
| Repositorio: interfaz en Application, implementación afuera (D2) | SmartPOS, univo, la guía | Puerto (Application) + adaptador (Infrastructure) | `IObraRepository` → `ObraRepositoryEnMemoria` |
| Comando + handler en el mismo archivo | jasontaylor `CreateTodoList.cs` | Organelo de Application | `Ventas.Application/CrearPedido.cs` |
| `DependencyInjection.cs` por capa | Todos | Cada célula se registra con **una** línea | `AddCatalogoModule()`, `AddVentasModule()` |
| `InternalsVisibleTo` para proteger el ADN | — | Solo los organelos propios tocan el núcleo | `Pedido.AsignarId` solo desde `Ventas.Infrastructure` |
| Error → ProblemDetails | EasyPOS `ApiController`, jasontaylor `ProblemDetailsExceptionHandler` | **Sistema inmune** del organismo | `Musa.Api/ResultadosHttp.cs` |
| `Directory.Build.props`, warnings como errores | VerticalSlice, jasontaylor | Condiciones del medio para todas las células | `Directory.Build.props` |
| Bus en memoria con `Channel` | NetMentor Avanzada, lección 23 | Torrente sanguíneo | `Musa.Messaging` |
| Outbox + Quartz | SmartPOS `Outbox/` | Hormonas confiables (etapa 3) | Pendiente |
| Organizar por funcionalidad | VerticalSlice · crítica de NetMentor | **Célula procariota** | `Musa.Notificaciones` |

### Por qué esto resuelve el debate de las referencias
- **NetMentor:** "Clean es sobreingeniería para un CRUD" → las células simples son **procariotas**, sin capas.
- **jasontaylor y SmartPOS:** Clean completa → se usa **solo en células eucariotas** con dominio rico.
- **VerticalSlice:** organizar por funcionalidad → cada célula **es** un corte vertical grande del negocio.
- **D2, repositorio o DbContext:** se decide **por célula**. Catálogo y Ventas usan repositorio; Reportes puede usar SQL directo.

---

## 3. El diccionario: biología → software → Musa

| Biología | Software | En Musa |
|---|---|---|
| **Organismo** | Host: une células y bus | `Musa.Api` |
| **Célula** | Módulo autónomo (*bounded context*) | Catálogo, Inventario, Ventas, Clientes, Galerías… |
| **Membrana** | Proyecto `*.Contracts`: interfaces, DTOs, eventos de integración | `ICatalogoApi`, `ObraEnVenta`, `PedidoCreado` |
| **Núcleo / ADN** | Capa **Domain**: entidades, value objects, reglas | `Obra`, `Precio`, `Pedido` |
| **Organelos** | Capas **Application** e **Infrastructure** | Handlers, repositorios, EF Core |
| **Citoplasma** | Datos propios: su DbContext y sus tablas | Catálogo es dueño de `Productos` y `Categorias` |
| **Código genético universal** | `SharedKernel`: lo que todas las células comparten (mínimo) | `Result`, `Error`, `Entidad` |
| **Señal intracelular** | Evento de dominio | `PedidoRealizado` |
| **Señal directa** (sinapsis) | Consulta o comando a la membrana de otra célula | Ventas → `ICatalogoApi.ObtenerObraAsync` |
| **Hormona** | Evento de integración | `PedidoCreado` |
| **Receptor** | Handler de un evento de integración | `EnviarReciboAlCrearPedido` |
| **Torrente sanguíneo** | Bus de eventos (en memoria → RabbitMQ) | `IBusEventos` |
| **Sistema inmune** | Validación, autenticación, ProblemDetails | `ResultadosHttp`, `[Required]`, JWT |
| **Homeostasis** | Health checks, logs, métricas, reintentos | `/health`, Aspire dashboard |
| **Procariota / eucariota** | Módulo de 1 proyecto / módulo con capas Clean | Notificaciones / Ventas |
| **Mitosis** | Extraer un módulo a microservicio | Notificaciones, primero |
| **Apoptosis** | Retirar sin romper: soft delete, versionado | `obra.Retirar()`, `Activo = 0` |
| **Ecosistema** | Integración con otros sistemas | Galerías externas (modelo Farfetch) |

---

## 4. Las células de Musa

| Célula | Tipo | Dueña de (tablas) | Membrana: qué se le puede **pedir** | Hormonas que **libera** | Reacciona a |
|---|---|---|---|---|---|
| **Catálogo** | Eucariota | `Categorias`, `Productos` (datos y precio) | `ObtenerObra`, `BuscarObras` | `ObraPublicada`, `PrecioCambiado` | — |
| **Inventario** | Eucariota | `Productos.Stock` → a futuro, tabla `Stock` propia | `ReservarStock`, `LiberarStock` | `StockAgotado` | `PedidoCancelado` |
| **Ventas** | Eucariota | `Pedidos`, `DetallePedidos` | `CrearPedido`, `CancelarPedido` | `PedidoCreado`, `PedidoCancelado`, `PedidoCompletado` | `PagoAprobado`, `PagoRechazado` |
| **Clientes** | Eucariota | `Clientes`, `TiposCliente` | `ObtenerCliente`, `RegistrarCliente` | `ClienteRegistrado` | `PedidoCompletado` (sube a Frecuente/VIP) |
| **Organización** | Procariota | `Paises`, `Sucursales`, `Empleados` | `ObtenerSucursal`, `ObtenerEmpleado` | — | — |
| **Pagos** *(futura)* | Eucariota | `Pagos` | `AutorizarPago` | `PagoAprobado`, `PagoRechazado` | `PedidoCreado` |
| **Galerías** *(futura, Farfetch)* | Eucariota | `Galerias`, `Comisiones` | `ObtenerGaleria` | `ComisionCalculada` | `PedidoCompletado` |
| **Notificaciones** | Procariota | — | — | — | `PedidoCreado`, `StockAgotado`, `ClienteRegistrado` |
| **Reportes** | Procariota | Vistas de solo lectura | `VentasDiarias`, `TopObras` | — | Las que necesite para sus proyecciones |

> 🩸 **Reportes** es la única célula autorizada a leer varios citoplasmas, y **solo para leer**: con tus consultas SQL (CTE, ventanas) o con proyecciones armadas a partir de hormonas.

---

## 5. Una conversación entre células: "un cliente compra una obra"

```
 Cliente ──HTTP──▶ Musa.Api (sistema inmune: JSON válido, autenticado)
                      ▼
   VENTAS.Application · CrearPedidoHandler
      │ 1. ── "¿obra 1?" ─────────────────────────────▶ CATÁLOGO (membrana ICatalogoApi)
      │    ◀── Result<ObraEnVenta>  |  Error NoEncontrada / NoDisponible ──
      │ 2. pedido.AgregarLinea(1, 2299.99, 2)   ← ADN valida (cantidad > 0, sin repetidos)
      │ 3. pedido.Confirmar()                   ← ADN registra PedidoRealizado (intracelular)
      │ 4. repositorio.Agregar(pedido)          ← organelo guarda en su citoplasma
      │ 5. traduce PedidoRealizado → 🩸 PedidoCreado y lo publica en el bus
      ▼                                              │
   201 Created                                       ├──▶ NOTIFICACIONES: envía el recibo
                                                     ├──▶ PAGOS: autoriza el cobro (futuro)
                                                     ├──▶ GALERÍAS: calcula la comisión (futuro)
                                                     └──▶ REPORTES: actualiza ventas del día
```

### Así responde el prototipo (probado)
| Petición | Respuesta | Quién decidió |
|---|---|---|
| `GET /api/obras/1` | `200 {"productoId":1,"nombre":"Óleo Atardecer en los Andes","precio":2299.99}` | Catálogo |
| `GET /api/obras/99` | `404` ProblemDetails `Obra.NoEncontrada` | ADN de Catálogo |
| Pedido: obra 1 × 2 + obra 21 × 3 | `201 {"pedidoId":201,"total":4644.95}` + log `Recibo enviado: pedido 201, 2 obra(s)` | Ventas + Catálogo; Notificaciones reaccionó sola |
| Pedido de la obra 29 (retirada) | `409` `Obra.NoDisponible` | ADN de Catálogo (`obra.Retirar()`) |
| Pedido de la obra 99 | `404` `Obra.NoEncontrada` | Catálogo, vía membrana |
| Cantidad 0 | `400` `Pedido.CantidadInvalida` | ADN de Ventas |
| Sin líneas | `400` `Pedido.SinLineas` | ADN de Ventas |

Los IDs y precios (1 → 2299.99, 21 → 14.99, 29 → 42.99) son los de tu base `Musa`. Solo el pedido válido generó un recibo: las peticiones rechazadas no liberaron hormonas.

---

## 6. Anatomía de una célula en .NET

```
src/
├── Musa.Api/                               ← ORGANISMO: Program.cs + sistema inmune (ResultadosHttp)
├── BuildingBlocks/
│   ├── Musa.SharedKernel/                  ← CÓDIGO GENÉTICO: Result, Error, Entidad, IEventoDominio
│   └── Musa.Messaging/                     ← TORRENTE: IEventoIntegracion, IReceptor<T>, IBusEventos
└── Modules/
    ├── Catalogo/                           ← CÉLULA EUCARIOTA
    │   ├── Musa.Catalogo.Contracts/        ←   MEMBRANA: ICatalogoApi, ObraEnVenta
    │   ├── Musa.Catalogo.Domain/           ←   ADN: Obra, Precio, CatalogoErrores
    │   ├── Musa.Catalogo.Application/      ←   organelos: IObraRepository, CatalogoApi (implementa la membrana)
    │   └── Musa.Catalogo.Infrastructure/   ←   organelos: repositorio (memoria → EF Core), AddCatalogoModule
    ├── Ventas/                             ← CÉLULA EUCARIOTA (misma forma)
    │   ├── Musa.Ventas.Contracts/          ←   MEMBRANA: PedidoCreado (hormona)
    │   ├── Musa.Ventas.Domain/             ←   ADN: Pedido, LineaPedido, PedidoRealizado, VentasErrores
    │   ├── Musa.Ventas.Application/        ←   CrearPedidoCommand + CrearPedidoHandler
    │   └── Musa.Ventas.Infrastructure/     ←   repositorio, AddVentasModule
    └── Notificaciones/                     ← CÉLULA PROCARIOTA
        └── Musa.Notificaciones/            ←   un proyecto: receptor de PedidoCreado
```

### Las 6 leyes del organismo
| # | Ley | Mundo | Cómo se cumple en .NET |
|---|---|---|---|
| 1 | Dentro de una célula, todo depende **hacia el dominio** | Clean | `Domain` sin referencias a capas; `Infrastructure` → `Application` → `Domain` |
| 2 | Una célula solo referencia **membranas** ajenas | Kay | `Ventas.Application` → `Catalogo.Contracts` ✅ · → `Catalogo.Domain` ❌ |
| 3 | Las implementaciones son `internal` | Kay | `CatalogoApi`, los repositorios y los receptores son `internal sealed`; solo se exponen por DI |
| 4 | Cada célula es dueña de sus datos; nada de JOIN entre citoplasmas | Kay | Un DbContext por célula (`CatalogoDbContext`); si Ventas necesita el nombre de la obra, lo **pide** o lo **copia** |
| 5 | Por la membrana salen DTOs y hormonas, **nunca entidades** | Kay + Clean | `ObraEnVenta` en lugar de `Obra`; `PedidoCreado` en lugar de `PedidoRealizado` |
| 6 | Las hormonas son hechos en pasado e inmutables | Kay | `sealed record PedidoCreado(...)`; para cambiarlas se crea una versión nueva |

**Vigilancia:** las leyes 1–3 se verifican con **tests de arquitectura** (NetArchTest.Rules o ArchUnitNET), por ejemplo "ningún tipo de `Musa.Ventas.*` depende de `Musa.Catalogo.Domain`". Así la membrana no se rompe por accidente.

### La tensión honesta: tu base actual
La base `Musa` es **un solo citoplasma compartido** (esquema `dbo`), con FK entre tablas de distintas células (`DetallePedidos → Productos`, `Pedidos → Clientes`). Plan:
1. **Ahora:** se respetan las leyes **en el código** (ley 4); las FK siguen protegiendo la integridad.
2. **Etapa 3:** cada célula mueve sus tablas a su esquema (`ALTER SCHEMA ventas TRANSFER dbo.Pedidos;`).
3. **Antes de la mitosis:** se quitan las FK cruzadas y la consistencia pasa a mantenerse con hormonas (consistencia eventual).

---

## 7. Cómo crece el organismo (escalabilidad por etapas)

| Etapa | Organismo | Qué cambia | Cuándo pasar a la siguiente |
|---|---|---|---|
| **1. Unicelular** | Célula Catálogo (fases 1–5) | Clean por dentro; todavía sin membrana | Cuando aparece una segunda área de negocio (pedidos) |
| **2. Multicelular** | Monolito modular (fase 6, como el prototipo) | Membranas `*.Contracts`, mensajes directos y hormonas por `Channel` | Cuando perder una hormona por un reinicio deja de ser aceptable |
| **3. Hormonas confiables** | + Outbox | La hormona se guarda en la **misma transacción** que el pedido (`OutboxMessages`); un proceso de fondo la reparte con reintentos; receptores **idempotentes**; esquemas por célula | Cuando una célula necesita escalar o desplegarse por separado |
| **4. Mitosis** | Monolito + 1–2 servicios | Se extrae una célula (Notificaciones o Reportes); el bus pasa a RabbitMQ o Azure Service Bus. **Las demás células no cambian**: dependen de su `Contracts`, no de dónde corre | Cuando hay organismos externos que integrar |
| **5. Ecosistema** | Musa + galerías externas | Las galerías publican obras por la API pública o webhooks | — |

> ⚠️ **No hagas mitosis por moda.** Un microservicio agrega red, despliegue, observabilidad y consistencia eventual. Se divide una célula solo cuando **ella** lo necesita: carga, ritmo de cambio o un equipo propio.

### Referencias para cada etapa
| Etapa | Mira | Dónde |
|---|---|---|
| 1 · Clean dentro de una célula | 4 capas, DI por capa, repositorio | `../README.md` fases 1–5 · SmartPOS · jasontaylor |
| 2 · Membranas y hormonas | `*.Contracts`, `IBusEventos`, traducción de eventos | `../prototipo-celular/` · NetMentor Avanzada, lección 23 (Channels) |
| 2 · Eventos de dominio automáticos | `DispatchDomainEventsInterceptor` | jasontaylor `src/Infrastructure/Data/Interceptors/` |
| 3 · Outbox | `OutboxMessage`, `ProcessOutboxMessagesJob` | SmartPOS `src/SmartPOS.Products.Infrastructure/Outbox/` |
| 4 · Microservicios | Eventos de integración, RabbitMQ, idempotencia | Skill `dotnet-microservices` (pídemelo) · NetMentor Arquitecturas, lección 6 |
| 4 · Orquestación local | AppHost | jasontaylor `src/AppHost` (Aspire) |

---

## 8. Homeostasis: que el organismo se cuide solo

| Señal vital | Herramienta | Pregunta que responde |
|---|---|---|
| Pulso | `/health` por célula | ¿Está viva cada célula y su base? |
| Temperatura | Logs estructurados con `PedidoId` y el `Id` de la hormona | ¿Qué conversación falló y dónde? |
| Análisis de sangre | Métricas: pedidos/min, hormonas pendientes | ¿El torrente se está tapando? |
| Sistema nervioso | Trazas distribuidas (OpenTelemetry, Aspire) | ¿Cuánto tardó cada salto Ventas → Catálogo? |
| Sistema inmune | Validación en la membrana, rate limiting, JWT | ¿Qué peticiones no deberían entrar? |
| Cicatrización | Reintentos con espera, *dead letter* | ¿Qué hacemos con lo que falló siempre? |

## 9. El "sistema vivo" de Kay en tu día a día
- `dotnet watch`: cambias código y la API se recarga sola.
- **Scalar** (`/scalar`): manipulación directa de la API.
- **Aspire dashboard**: ves las conversaciones entre células en vivo.
- **Archivos `.http`** y tests rápidos por célula: retroalimentación en segundos.
- **El prototipo**: un organismo pequeño para experimentar antes de tocar la API real.

---

## 10. Plan de adopción (conecta con las 9 fases de la guía)

| Fase | Paso celular | Mundo que más se usa |
|---|---|---|
| 1–2 | **Unicelular:** célula Catálogo (Categorías + Productos) | Clean |
| 3 | Casos de uso como **mensajes** (comando + handler) | Clean + Kay |
| 4 | `Result` = la respuesta del café: "aquí está tu sándwich" o "nos quedamos sin pan" | Kay + Clean |
| 5 | **ADN rico** en Catálogo: `Precio`, `CodigoProducto`, `Obra.Crear` | Clean (DDD) |
| 6 | **Multicelular:** nacen las membranas y las células Ventas e Inventario; primera hormona | Kay |
| 7 | Célula **Reportes** procariota de solo lectura (tus CTE) | Kay (biología) |
| 8 | Tests por célula + **tests de arquitectura** que vigilan las 6 leyes | Los dos |
| 9 | **Homeostasis** y, si hace falta, **outbox** | Kay |
| Después | **Mitosis** de Notificaciones como primer microservicio de práctica | Kay |

---

## Ejercicio: diseña antes de programar
Siguiendo el consejo final del artículo sobre Kay, escribe la **conversación** de estas acciones antes de crear clases. Para cada una, marca qué pasa **dentro** de cada célula (Clean) y qué viaja **entre** células (Kay):
- [ ] "Un cliente **cancela** un pedido" (¿quién devuelve el stock? ¿qué hormona se libera?)
- [ ] "Una galería **publica** una obra nueva" (¿qué célula es la dueña? ¿quién reacciona?)
- [ ] "Una obra se **agota**" (¿qué regla del ADN lo detecta? ¿a quién le importa?)
- [ ] "Un cliente pasa a **VIP**" después de su quinto pedido (¿qué célula lleva la cuenta?)

Cuando las tengas, pídeme una revisión como con los ejercicios SQL.

---

## 11. El organismo completo: lo que se construyó
El prototipo creció de 3 células en memoria a un organismo que lee, manipula y analiza las **9 tablas** de `musa-sqlserver`. Así quedó contra el plan de la sección 4:

| Del plan | Lo construido | Por qué |
|---|---|---|
| Catálogo + Inventario | **Catálogo** con stock incluido (`Obra.Stock`, `ReservarAsync`, `LiberarAsync`) | `Stock` es una columna de `Productos`. Separar Inventario exige una tabla propia (etapa 3). |
| Clientes eucariota | **Clientes procariota** (ribosoma) | Hoy no tiene reglas que proteger; cuando aparezca «pasa a VIP», gana capas. |
| Organización procariota | **Organización procariota** (ribosoma) | Igual que el plan. |
| Reportes | **Consultas**: solo lectura sobre las 9 tablas, con los 89 ejercicios de lectura | Es la única célula autorizada a leer varios citoplasmas, y solo para leer. |
| Ventas, Notificaciones | Iguales, más la máquina de estados, la saga (D12) y la auditoría de precios | — |

### Las tres analogías de Kay, en el código
1. **Células que se hablan por mensajes.** Membranas (`ICatalogoApi`), hormonas (`PedidoCreado`, `PrecioActualizado`, `StockAgotado`…) y resiliencia: si un receptor falla, el pedido igual se crea. El **sistema inmune** (`SistemaInmune` + `SistemaInmuneHttp`) reconoce las violaciones de la base y las convierte en 400/409/503. El **microscopio** deja mirar el torrente en vivo (Server-Sent Events) sin frenarlo: cada espectador tiene un `Channel` acotado que descarta lo más viejo.
2. **El escritorio (Xerox PARC).** `wwwroot/index.html`: cada tabla es una hoja que se arrastra, se apila y se edita en el lugar. Las hojas se dibujan **desde el esquema** que el ribosoma lee del modelo de EF, sin conocer la tabla.
3. **El Dynabook.** Un cuaderno para pensar: cada ejercicio se corre y muestra el T-SQL oficial, el SQL que salió de verdad (el **electrocardiograma**, un interceptor de EF con `AsyncLocal`), el tiempo y las filas.

### Biología nueva
| Biología | Software |
|---|---|
| **Ribosoma** | `Musa.Ribosoma`: lee el ARN mensajero (el modelo de EF) y sintetiza la proteína (los endpoints CRUD) |
| **Sistema inmune** | `SistemaInmune`: reconoce antígenos (errores 547, 2627, 515, base caída) y responde con ProblemDetails |
| **Electrocardiograma** | `Electrocardiograma`: cada comando SQL, con su duración, por petición |
| **Signos vitales** | `/api/organismo/signos-vitales`: GC (generaciones, LOH, pausas), hilos, carga del sistema (P/Invoke a `getloadavg`) |
| **Compensación** | La saga de Ventas: si guardar falla, devolver lo reservado (D12) |

