# Prototipo celular de Musa: Kay entre células, Clean dentro

Organismo mínimo que muestra la [arquitectura celular](../docs/arquitectura-celular.md). **No usa base de datos**: los repositorios guardan en memoria, con IDs y precios reales de la base Musa.

| Proyecto | Rol biológico | Mundo |
|---|---|---|
| `src/Musa.Api` | Organismo: `Program.cs` + sistema inmune (`ResultadosHttp`) | — |
| `src/BuildingBlocks/Musa.SharedKernel` | Código genético universal: `Result`, `Error`, `Entidad` | Clean |
| `src/BuildingBlocks/Musa.Messaging` | Torrente sanguíneo: bus con `System.Threading.Channels` | Kay |
| `src/Modules/Catalogo/Musa.Catalogo.Contracts` | Membrana: `ICatalogoApi`, `ObraEnVenta` | Kay |
| `src/Modules/Catalogo/Musa.Catalogo.Domain` | ADN: `Obra`, `Precio` (value object), `CatalogoErrores` | Clean |
| `src/Modules/Catalogo/Musa.Catalogo.Application` | Organelos: `IObraRepository`, `CatalogoApi` (implementa la membrana) | Clean |
| `src/Modules/Catalogo/Musa.Catalogo.Infrastructure` | Organelos: repositorio en memoria, `AddCatalogoModule()` | Clean |
| `src/Modules/Ventas/Musa.Ventas.Contracts` | Membrana: hormona `PedidoCreado` | Kay |
| `src/Modules/Ventas/Musa.Ventas.Domain` | ADN: `Pedido` (agregado), evento de dominio `PedidoRealizado` | Clean |
| `src/Modules/Ventas/Musa.Ventas.Application` | `CrearPedidoCommand` + `CrearPedidoHandler`: pide a Catálogo y traduce evento → hormona | Los dos |
| `src/Modules/Ventas/Musa.Ventas.Infrastructure` | Repositorio en memoria, `AddVentasModule()` | Clean |
| `src/Modules/Notificaciones/Musa.Notificaciones` | Célula procariota: receptor de `PedidoCreado` | Kay |

## Probarlo con Swagger
```bash
dotnet run --project src/Musa.Api --launch-profile http
```
Se abre el navegador en **http://localhost:5162/swagger** (también puedes entrar a `http://localhost:5162/`, que redirige ahí).

| Grupo en Swagger | Endpoint | Qué probar |
|---|---|---|
| **Célula Catálogo** | `GET /api/obras/{id}` | `1` y `21` (200) · `29` retirada (409) · `99` no existe (404) |
| **Célula Ventas** | `POST /api/pedidos` | El cuerpo de abajo (201); luego cantidad `0` (400), la obra repetida (400) y la obra `29` (409) |

```json
{
  "clienteId": 81,
  "lineas": [
    { "productoId": 1,  "cantidad": 2 },
    { "productoId": 21, "cantidad": 3 }
  ]
}
```
👀 Deja visible la **terminal** donde corre la API: cada pedido creado muestra `Recibo enviado…`. Lo escribe Notificaciones, la célula que reaccionó a la hormona.

**Cómo está configurado** (`src/Musa.Api/Program.cs`):
- `AddOpenApi()` + `MapOpenApi()`: .NET genera el documento en `/openapi/v1.json`.
- `UseSwaggerUI(...)` (paquete `Swashbuckle.AspNetCore.SwaggerUI`): solo la **interfaz** de Swagger, leyendo ese documento. Es la combinación recomendada desde .NET 9, cuando la plantilla dejó de incluir Swashbuckle completo.
- `.WithTags("Célula …")`: cada célula aparece como un grupo.
- `.Produces…()` y `.ProducesProblem(...)`: documentan las respuestas posibles (201, 400, 404, 409).
- Solo en **Development**; `launchSettings.json` tiene `"launchUrl": "swagger"`.
- Alternativa más moderna: **Scalar**, la que usa la guía de la API (`app.MapScalarApiReference()`).

## Probarlo con curl
```bash
dotnet run --project src/Musa.Api
```
```bash
B=http://localhost:<puerto>/api; J='Content-Type: application/json'
curl $B/obras/1                                                                     # 200
curl -X POST $B/pedidos -H "$J" -d '{"clienteId":81,"lineas":[{"productoId":1,"cantidad":2},{"productoId":21,"cantidad":3}]}'
                                         # 201 {"pedidoId":201,"total":4644.95} + "Recibo enviado…" en la consola
curl -X POST $B/pedidos -H "$J" -d '{"clienteId":81,"lineas":[{"productoId":29,"cantidad":1}]}'   # 409 obra retirada
curl -X POST $B/pedidos -H "$J" -d '{"clienteId":81,"lineas":[{"productoId":1,"cantidad":0}]}'    # 400 cantidad inválida
```

---

## Cómo se creó, paso a paso (dotnet CLI)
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
- [ ] `dotnet run --project src/Musa.Api` y prueba las peticiones del inicio de este archivo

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
6. **Reemplaza un adaptador:** cambia `ObraRepositoryEnMemoria` por uno con EF Core contra `musa-sqlserver` (la fase 1 de la guía). Domain y Application **no cambian**.
