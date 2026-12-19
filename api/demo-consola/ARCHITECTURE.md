# ARCHITECTURE.md · Musa demo en consola

> Folleto de entrada para quien herede este código. Dice qué es, qué **no** es, dónde va cada cambio, qué se decidió (y qué se descartó), qué riesgos se aceptaron y qué pruebas vigilan que todo siga cumpliendo lo prometido. Sigue la plantilla del anexo I del *Plan estratégico FDE v2*.
>
> Regla: este archivo se actualiza **en el mismo commit** que cambia la estructura. Una decisión que no está escrita no existe.

## Propósito

Mostrarle a un cliente, y en una entrevista técnica, que el código de una tienda online de arte puede **crecer sin reescribirse**. Usa las 9 tablas reales de la base Musa y recorre 18 escenas: los 11 conceptos de diseño (Alan Kay, OOP, SOLID, DI, async, paralelo, eventos, Rx, acoplamiento, composición) y siete evoluciones reales (ventas por subdivisión, organigrama, variantes, un ente externo, dinero con moneda, Musa como vendedor #1, ejemplares con reserva atómica).

**Criterio de éxito:** cada requerimiento nuevo **agrega** piezas y ajusta pocas; las pruebas escritas antes del cambio siguen en verde sin cambiar sus expectativas.

## Qué NO es

- **No es la API de Musa.** La API vive en [`../`](../README.md) con arquitectura celular (Kay entre células, Clean dentro; [D9](../docs/decisiones.md)). Este demo es el **laboratorio** donde se ensaya cada evolución antes de llevarla allá.
- **No escribe en la base.** Con `MUSA_CONN` solo hace `SELECT`. Pedidos, variantes, geografía y organigrama viven en memoria.
- **No es un marketplace (todavía).** El modelo ya conoce vendedores y sub-pedidos (escena 17), pero Musa es el único vendedor real, todo se cobra en la moneda base, el estado es del pedido entero y no hay liquidaciones. La sección *Hacia la plataforma* dice cómo llegar sin caos.
- **No es una red social.** No hay cuentas, obras, publicaciones ni seguidores. La sección *Hacia la red social* explica por qué se diseñaría **al lado** del comercio y no dentro.
- **No es la fuente de verdad** de ningún dato: eso es la base Musa (`sqlserver/01_crear_tablas.sql`).

## Estilo y mapa de módulos

**Monolito en un solo proyecto, organizado por carpetas** (un organismo procariota: ver DC1).

| Carpeta | Responsabilidad | Puede depender de |
|---|---|---|
| `Dominio/` | Las células y sus reglas: `Pedido`, `Variante`, descuentos, cargos de envío, `Organigrama`, `Subdivision`, `Resultado`, y los **puertos** de salida (`IPasarelaEmail`, `IPasarelaWhatsApp`) | nada del demo: lo vigila `NucleoLimpioTests` |
| `Aplicacion/` | Casos de uso que orquestan sin calcular: `ServicioPedidos` | Dominio, contratos de Datos y Mensajeria |
| `Datos/` | Contratos de lectura (`ILectorCatalogo`, `ILectorVariantes`, `IRepositorioPedidos`…) y sus implementaciones en memoria o SQL Server | Dominio |
| `Mensajeria/` | El bus (`Channel`), las hormonas (`PedidoCreado`, `PedidoEnviado`) y los receptores (Inventario, Notificaciones, Lealtad, Analítica) | Dominio, Datos |
| `Salida/` | **Adaptadores** de los puertos: consola para los avisos, `PaisesRestCountries` (anticorrupción) y `Contratos/` con las respuestas grabadas de entes externos | Dominio, `Ui`, `HttpClient` |
| `Escenas/` | Una clase por escena (`IEscena`); se descubren por reflexión | todo |
| `Program.cs` | **Raíz de composición**: el único lugar que conoce clases concretas | todo |
| `tests/Musa.Demo.Tests/` | Funciones de aptitud | el demo |

```mermaid
flowchart LR
    U[Persona en consola] --> P[Program.cs<br/>raíz de composición]
    P --> E[Escenas 1–18]
    E --> S[ServicioPedidos]
    S --> D[Pedido · la célula]
    S --> L[(ILectorCatalogo<br/>ILectorVariantes<br/>memoria o SQL solo lectura)]
    S -- PedidoCreado / PedidoEnviado --> B{{Bus · Channel}}
    B --> I[Inventario]
    B --> N[Notificaciones]
    B --> Y[Lealtad]
    B --> A[Analítica]
```

## Conceptos clave (glosario)

| Término | Significa aquí | No confundir con |
|---|---|---|
| **Célula** | Objeto que protege su estado y solo cambia por mensajes (`Pedido`, `Organigrama`) | una clase con setters públicos |
| **Membrana** | Los métodos públicos que validan cada mensaje y responden `Resultado` | una excepción |
| **Hormona** | Evento de integración en el bus; quien publica no sabe quién escucha | `Pedido.EstadoCambiado`, que es un `event` local y síncrono |
| **Foto** | Dato copiado al pedido en el momento de la venta: `PrecioUnitario`, `SubdivisionEnvioId`, `Descripcion` | el valor actual del catálogo |
| **Producto** | La idea: título, técnica, categoría | lo que se vende |
| **Variante** | Lo que entra al carrito, con su precio, stock y SKU (A4/A3, original/lámina) | ejemplar |
| **Variante única** | La que hereda el id de su producto: el caso de siempre | una variante "por defecto" con id nuevo |
| **Ejemplar** | Una unidad física concreta (la foto 3/5, el original). Solo las variantes `PorEjemplar` se venden así | variante; "stock 1" |
| **Reserva** | El apartado atómico de un ejemplar para un pedido; vence a los 15 minutos salvo que se confirme la venta | un `if` que lee y luego escribe |
| **Subdivisión** | Región en Chile, provincia en Ecuador (ISO 3166-2). El cliente dijo "estado" | estado |
| **Puerto** | Interfaz en `Dominio/` escrita en **nuestro** idioma, según lo que necesitamos (`IPasarelaEmail`, `IFuentePaises`) | el SDK o la API del proveedor |
| **Adaptador anticorrupción** | Clase en `Salida/` que habla con el ente externo y **traduce** su modelo al nuestro; su DTO nunca sale de ahí | un DTO del proveedor usado en el dominio |
| **Dinero** | Monto **con** moneda ISO 4217. Sumar monedas distintas lanza: es un bug, no una regla | `decimal` |
| **Moneda base** | La moneda en que Musa fija sus precios. Supuesto provisional: USD (G6) | la moneda del país del cliente |
| **Vendedor** | Quien vende: Musa (#1) o, mañana, una galería o boutique. Tiene una tasa de comisión | `Sucursal`, que es un local de Musa |
| **Sub-pedido** | La parte de un pedido que corresponde a un vendedor. El cliente paga un pedido; cada vendedor ve y envía su sub-pedido | un pedido aparte por vendedor |
| **Comisión** | Lo que Musa cobra por cada venta de otro vendedor; lo demás se **liquida** al vendedor | descuento |
| **Caso más simple** | Regla de evolución: generalizar para que lo de hoy sea el caso trivial del modelo nuevo | caso especial con `if` |
| **Cuenta** *(propuesto)* | Una persona u organización; comprador, creador, vendedor y seguidor son **roles** | `Cliente`, que hoy es solo comprador |
| **Obra** *(propuesto)* | Lo que un creador hizo, se venda o no | `Producto` (la obra puesta en venta) |
| **Publicación** *(propuesto)* | Un momento en el feed que muestra una obra, un proceso o un boceto | `Obra` |

## Contratos

- Entre módulos solo viajan **datos** (`record` inmutables) y **mensajes** (`Resultado`, eventos).
- Las hormonas **solo crecen**: un campo nuevo va **opcional y al final** (`SubdivisionEnvioId`, `Variantes`). Nunca se renombra ni se quita un campo.
- Todo receptor es **tolerante**: entiende el evento viejo y el nuevo (`Inventario`).
- Las reglas intercambiables cumplen su contrato de Liskov, por ejemplo `0 ≤ IReglaDescuento.Calcular(s) ≤ s`.

## Restricciones

- **Del cliente:** la base Musa no se modifica desde el demo; sus filas son reales (incluidas sus contradicciones).
- **Nuestras:** un solo proceso y un solo proyecto; el bus es en memoria (si el proceso cae, los eventos pendientes se pierden); `CatalogoEnMemoria` tiene una muestra de 12 de los 39 productos.

## Decisiones

| # | Decisión | Descartado | Revisar si |
|---|---|---|---|
| DC1 | Un proyecto con carpetas | Células con 4 capas como `prototipo-celular` (oculta los conceptos detrás de la estructura) | una escena necesita mostrar fronteras de ensamblado |
| DC2 | Filas reales de Musa en memoria; SQL solo lectura | Datos inventados (pierde credibilidad); escribir en la base (riesgo) | se necesita persistir pedidos |
| DC3 | Errores de negocio como `Resultado` | Excepciones para reglas esperadas | — (alineado con D4 de la API) |
| DC4 | Bus en memoria con `Channel` | `event` de C# para integrar módulos (acopla); broker real (infraestructura antes que negocio) | un receptor corre en otro proceso |
| DC5 | La foto en el detalle | Leer el catálogo al reportar (la historia cambia sola) | — |
| DC6 | Datos antes que despliegues: subdivisiones y variantes son filas | `if (pais == "CL")`, `if (producto == 22)` | — |
| DC7 | La variante única hereda el id del producto | Columna `Talla` en Productos; `ProductoModa : Producto`; dos modelos separados para arte y moda | — |
| DC8 | Las hormonas evolucionan con campos opcionales al final | Renombrar campos; versionar todo el evento por cada cambio | un cambio no se puede expresar agregando |
| DC9 | Pruebas de caracterización **antes** de cada cambio estructural | Probar solo lo nuevo | — |
| DC14 | Puertos por canal en el dominio, adaptadores en `Salida/` (cierra R1) | Una sola `ISalida` con `switch` por canal; dejar `Ui.Info` dentro del dominio | un canal necesita datos que el puerto no trae (dirección, teléfono) |
| DC15 | Todo ente externo entra por un **puerto en nuestro idioma** y un **adaptador anticorrupción** en `Salida/` | Usar el SDK o los DTO del proveedor en el dominio (dependencia de un proveedor) | — |
| DC16 | La **resiliencia vive en el borde**: `IHttpClientFactory` + manejador estándar (tiempo de espera, reintentos con espera creciente, circuit breaker). Reintentos solo en lecturas; las escrituras llevan **clave de idempotencia** | `try/catch` con reintentos escritos a mano en cada caso de uso; `new HttpClient()` por llamada | un proveedor exige otra política |
| DC17 | Un dato externo usado en una venta (tipo de cambio, tarifa) se guarda como **foto**; los datos de referencia que casi no cambian (países) se **importan**, no se consultan en cada operación | Reconsultar al proveedor para reconstruir la historia | — |
| DC18 | `Dinero` como value object. Mezclar monedas **lanza** (bug); rechazar una variante de otra moneda es la membrana del `Pedido` con `Resultado` (negocio). La moneda del pedido es una **foto** | Seguir con `decimal` y una columna de moneda "al lado"; convertir automáticamente con un tipo de cambio fijo en el código | llega el cobro en otra moneda (tipo de cambio externo + foto) |
| DC19 | Musa es el **vendedor #1**: `VendedorId` opcional y al final en `Variante` y `DetallePedido` (foto), por defecto Musa. El sub-pedido es una vista del pedido agrupada por vendedor | Un pedido separado por vendedor (el cliente paga N veces); `if (vendedor == Musa)`; una plataforma nueva aparte | llegan estados de envío por vendedor (R17) |
| DC20 | Ejemplar + reserva **atómica** (compare-and-set; en SQL, `UPDATE` condicional con `@@ROWCOUNT = 1`). El pedido garantiza lo suyo (no repetir, moneda, estado); la reserva garantiza que nadie más lo tenga; si el pedido lo rechaza, la reserva se libera | "Stock 1" con un contador; leer y luego escribir; bloquear la tabla entera | la reserva pasa a la base (tabla `Ejemplares`) |
| DC10 *(abierta)* | Atributos de variante: ¿JSON en una columna o tabla `VarianteAtributos`? | Columnas fijas por atributo | al implementar facetas tipo Farfetch |
| DC11 *(propuesta)* | La red social es otro conjunto de contextos, unido al comercio por **un solo puente**: `Obra` ↔ `Producto` | Modelarla dentro del dominio de comercio (contadores de "me gusta" en `Productos`, `Cliente` con 60 columnas) | el puente necesita más de una relación |
| DC12 *(propuesta)* | **Cuenta con roles**; cada `Cliente` actual es una cuenta con rol comprador y Musa, una cuenta organización | Tablas separadas `Artistas`, `Seguidores`, `Vendedores` para la misma persona | el glosario G1 se cierra distinto |
| DC13 *(propuesta)* | El feed y las tendencias son **proyecciones** de eventos y el primer candidato a mitosis (D9) | Calcular el feed con joins al leer; separar Pedidos primero | el feed no escala dentro del monolito |

El ritual de cada evolución (escenas 12–14): **glosario → fijar lo actual con pruebas → expandir → cambiar lecturas → contraer**. En git se ve así: `1d8ed03` (pruebas) antes de `4626a0a` (variantes).

## Riesgos conocidos

| # | Riesgo | Severidad | Frecuencia | Respuesta |
|---|---|---|---|---|
| R1 | ~~`Dominio/Notificador.cs` escribía en consola (`Ui.Info`)~~ | — | — | **Resuelto** (DC14): puertos en el dominio, adaptadores en `Salida/`. Commits `a605191` (deuda registrada) → el siguiente (deuda pagada) |
| R2 | Los contratos (`ILector…`) viven en `Datos/`, junto a sus implementaciones | Baja | Siempre | Aceptado; en la API viven en `Application` (D2) |
| R3 | Asignar algo único (un id, un ejemplar) con "leer y luego escribir" | Alta con piezas únicas | — | **Mitigado** para ejemplares (escena 18, DC20): reserva atómica probada con 200 compradores concurrentes. El id del pedido en memoria es atómico (`Interlocked`); en la base, `IDENTITY` |
| R4 | Publicar la hormona no es parte de la transacción del pedido | Alta con dinero de terceros | Media | **Resolver** con bandeja de salida (*outbox*) antes de liquidar a vendedores |
| R5 | `ServicioPedidos` lee todos los clientes y variantes para usar uno | Media | Crece con el catálogo | Mitigar con lecturas por id al usar catálogos grandes |
| R6 | `Envio.cs` decide por ids de categoría (`[1, 2, 5]`) | Media | Crece con la taxonomía | Mitigar: reglas por capacidad (`Tiene("fragil")`) |
| R7 | ~~Montos como `decimal` sin moneda~~ | — | — | **Resuelto** (escena 16, DC18): `Dinero`, `Pedido.Moneda`, `PedidoCreado.Moneda`; Lealtad y Analítica ya no mezclan monedas. Falta convertir: necesita tipo de cambio |
| R15 | Los umbrales y montos fijos están en moneda base implícita: Corporativo «desde 2,000», envío 15 / 25 / 40, Lealtad «1 punto cada 100» | Alta al cobrar en otra moneda | Baja hoy | **Mitigar** cuando llegue el cobro en otra moneda: umbrales como `Dinero` o por moneda; hoy solo se crean pedidos en la base |
| R8 | `BusEnMemoria` no se detiene y `EsperarInactivoAsync` consulta cada 20 ms | Baja | — | Aceptado en el demo |
| R9 | Datos contradictorios: el óleo "original" tiene stock 399 | — | — | **Pregunta abierta** para el cliente, no un `if` |
| R16 | `Pedidos.SucursalID` y `EmpleadoID` son NOT NULL: suponen que vende Musa y que un empleado registra | Alta con ventas de terceros | Baja hoy | **Resolver** al abrir la primera galería: pasan al sub-pedido de Musa y dejan de ser obligatorios (contraer) |
| R17 | El estado es del pedido entero; en una plataforma cada vendedor envía por separado | Media | Baja hoy | **Después**: estado por sub-pedido y la hormona `SubPedidoEnviado` |
| R12 | Un proveedor cambia su esquema sin avisar | Media | **Ocurrió** el 2026-12-19: REST Countries retiró la v3.1 | **Mitigado** (escena 15): lector tolerante + contrato grabado + `Resultado.Falla` con el código del proveedor |
| R13 | Límite de uso del proveedor (`429`) o caída prolongada | Media | Media | **Mitigar**: caché con vencimiento, circuit breaker y degradación decidida por el negocio según la criticidad |
| R14 | Datos personales enviados a un tercero (o a una API de práctica) | Alta | Baja | **Resolver antes**: solo los datos mínimos; las APIs de práctica nunca reciben datos de clientes |
| R10 | `Notificaciones` avisa por **todos** los canales en **cada** evento | Alta con volumen social (spam) | Baja hoy | Preferencias, avisos en la app y resumen antes del primer "seguir" |
| R11 | Un detector de IA marca como generada la obra de un artista humano (autoinmunidad) | Alta: rompe la confianza de la comunidad | — | Procedencia como declaración + evidencia + revisión humana; nunca un booleano automático |

## Funciones de aptitud

| Propiedad que protege | Cómo se mide | Umbral | Estado |
|---|---|---|---|
| Lo que ya funcionaba sigue funcionando | `ComportamientoActualTests` (escenas 1, 2, 4, 8, 11, 13) | 100 % en verde, sin cambiar expectativas | ✓ automatizada |
| Variantes sanas | `VarianteTests`: id y SKU únicos, ninguna huérfana, el id viejo vive, evento viejo entendido | 100 % | ✓ automatizada |
| Las 18 escenas corren completas | `dotnet run -- --todas` sin excepciones | 0 errores | ◐ manual |
| Núcleo limpio | `NucleoLimpioTests`: firmas **e IL** de `Dominio/` sin `Datos`, `Mensajeria`, `Escenas`, `Aplicacion`, `Salida`, `Ui`, `Console`, SQL, DI ni `System.Net.Http` | 0 referencias, deuda conocida vacía | ✓ automatizada |
| El contrato de cada proveedor no cambió | `EnteExternoTests`: respuestas **grabadas** en `Salida/Contratos/` pasadas por el adaptador real | 100 % | ✓ automatizada |
| La caída de un proveedor no rompe Musa | caído, lento, 503, JSON roto y forma desconocida son `Resultado`; con respaldo, la respuesta llega igual | 0 excepciones | ✓ automatizada |
| Nunca un doble cobro | la clave de idempotencia se genera una vez por pedido y se reutiliza en cada intento | 0 | ✗ llega con la pasarela de pagos |
| Una obra única nunca está en dos pedidos activos | `EjemplarTests`: 2, 50 y 200 compradores concurrentes → 1 ganador; edición de 5 con 50 → 5 ganadores distintos; vencimiento, confirmación y compensación | 0 dobles ventas | ✓ automatizada |
| Nunca se suman monedas distintas | `DineroTests`: la suma mixta lanza; el pedido rechaza otra moneda; Analítica separa totales; Lealtad no da puntos sin tipo de cambio | 0 | ✓ automatizada |
| Ni un centavo se pierde entre vendedores | `VendedorTests`: la suma de los sub-pedidos es el subtotal; comisión + liquidación = subtotal, también con redondeo | 0 de diferencia | ✓ automatizada |
| Un vendedor solo ve lo suyo | `VendedorTests`: `SubPedidoDe` devuelve solo las líneas del vendedor | 0 líneas ajenas | ◐ en el dominio; falta en la API y en los datos |
| Lo social no toca el comercio | ningún módulo social escribe en tablas de comercio; las escenas 1–14 dan los mismos números | 0 escrituras | ✗ llega con DC11 |
| Bloquear es absoluto | quien está bloqueado no ve, comenta ni menciona | 0 | ✗ llega con el grafo social |
| La autoría y la procedencia no se degradan | una republicación conserva al autor; "no entrenar" sobrevive a exportaciones | 0 | ✗ llega con la obra |

## Dónde iría un cambio

| Si piden… | Va en | Toca algo existente |
|---|---|---|
| Un descuento nuevo por tipo de cliente | clase `IReglaDescuento` + 1 línea en `Program.cs` | no |
| Un cargo de envío nuevo (prueba en casa, seguro) | clase `ICargoEnvio` + 1 línea | no |
| Un canal de aviso nuevo (SMS) | subclase de `Notificador` + su puerto en `Dominio/` + su adaptador en `Salida/` + 1 línea | no |
| Enviar avisos de verdad (SMTP) | adaptador nuevo en `Salida/` + 1 línea | no: el dominio no se entera |
| Integrar una API externa | clasificarla por criticidad → puerto en `Dominio/` → adaptador anticorrupción en `Salida/` → `AddHttpClient(...).AddStandardResilienceHandler()` en `Program.cs` → prueba de contrato | no |
| Reaccionar a una venta (puntos, reporte, recomendación) | receptor nuevo + `bus.Suscribir` | no |
| Un país con subdivisiones | filas en `GeografiaEnMemoria` | no |
| Un formato o edición de un producto | filas en `VariantesEnMemoria` | no |
| Devoluciones en N días | mensaje nuevo en `Pedido` + hormona nueva | sí: un estado nuevo en `EstadoPedido` |
| Una galería como vendedora | ver *Hacia la plataforma* | sí: es un salto de modelo |
| Una escena nueva | clase `IEscena` en `Escenas/` | no (se descubre sola) |

## Hacia la plataforma (Farfetch, Artsper o una mezcla)

El salto no es técnico: de **tienda** (un vendedor, stock propio) a **plataforma** (tres partes: comprador, vendedor y Musa, que cobra comisión y servicios). Antes de construir: estación de Intención, ¿quién paga y por qué?

**Regla:** cada paso generaliza de forma que lo actual sea el caso más simple.

| Escena | Paso | El caso de hoy | Riesgo que cierra |
|---|---|---|---|
| 16 ✓ | `Dinero` con moneda (hecha; falta la conversión) | una sola moneda | R7 |
| 17 ✓ | Musa = **vendedor #1**; pedido → sub-pedidos por vendedor (hecha; faltan el estado por sub-pedido y las liquidaciones) | un pedido con un solo sub-pedido | R16 (pendiente) |
| 18 ✓ | **Ejemplar** y reserva (hecha; falta pasar la reserva a la base) | variante fungible = contador | R3 |
| 19 | **Creador** (artista, marca, editorial). Se adelanta: es el puente con la red social | autor dentro del nombre | — |
| 20 | Curación (colecciones, exposiciones, tendencias) como **proyección de eventos** | `AnaliticaVentas` | — |
| 21 | **Negociación** como célula nueva | cero rondas = precio de lista | — |
| 22 | Liquidaciones con bandeja de salida y aprobación humana | no existe | R4 |

Contextos destino (módulos de un monolito, como en D9; mitosis solo si un equipo lo justifica): **Catálogo · Vendedores · Comercial · Pedidos · Pagos y liquidaciones · Logística · Curación**. Cada uno escribe solo en sus tablas; los demás se enteran por hormonas. Pagos, búsqueda y traducciones se **compran** antes de construirse.

## Hacia la red social (Cara, Artfol, DeviantArt, Behance, Artisteo)

No es más comercio: es otra especie. El comercio protege **dinero** con transacciones escasas y consistencia fuerte. La red social protege **personas y autoría** con interacciones abundantes, lecturas masivas (el feed) y consistencia eventual. Por eso el código debe estar listo para **convivir** con ella, no para absorberla (DC11).

| Reutiliza | Para |
|---|---|
| Bus, receptores y proyecciones (escenas 10 y 12) | aviso a seguidores, reputación, feed y tendencias |
| `Organigrama` (escena 13) | hilos de comentarios: árbol con `RespondeAId` y guardia de ciclos. **El grafo de seguidores no es un árbol**: A sigue a B y B sigue a A, así que se recorre con un conjunto de visitados, nunca con la recursión del organigrama |
| La célula con membrana | `Publicacion`, `Reto` y `Reporte` como células nuevas |
| Variante y la foto | "comprar esta obra" desde una publicación |

**Contextos nuevos:** Cuentas y roles · Perfil y portafolio · Grafo social · Conversación · Comunidad (retos y concursos) · Confianza y seguridad · Feed (solo proyecciones). **Puente único:** `Obra` ↔ `Producto`; el comercio publica `ObraVendida` y el feed la muestra, y ningún contexto lee las tablas del otro.

**Glosario abierto** (se cierra con el cliente antes de escribir código; fecha de corte por definir):

| # | Pregunta | Propuesta provisional |
|---|---|---|
| G1 | ¿Cuenta, Cliente, Artista y Vendedor son una entidad o varias? | Cuenta con roles (DC12) |
| G2 | ¿Gombrich (autor), Marni (marca) y un ilustrador son el mismo concepto? | `Creador` con un rol |
| G3 | ¿"Sin IA" lo declara el artista, lo detecta un sistema o lo verifica la comunidad? | Procedencia con revisión humana (R11) |
| G4 | ¿El fan art es una obra derivada? ¿Se puede vender? | Relación "inspirada en" + política de derechos |
| G6 | ¿En qué moneda están los precios de Musa? Los CSV no lo dicen | USD (`Dinero.MonedaBase`), a confirmar |
| G7 | ¿Quién absorbe el descuento por tipo de cliente: Musa o el vendedor? | Musa; la comisión se calcula antes del descuento |
| G5 | "Colección" ya significa galería de portafolio, selección curada y temporada | Un nombre distinto por contexto |

**Tamaño justo:** una red social con los 100 clientes de Musa está vacía (arranque en frío). La v1 sería perfil de creador + portafolio + seguir + aviso de obra nueva + "comprar esta obra": la comunidad como embudo hacia el comercio. Los comentarios llegan después y con moderación y bloqueo desde el primer día; los retos, cuando haya comunidad; el feed con algoritmo, al final (primero cronológico, sin IA). Imágenes, miniaturas y CDN se compran.

**Orden propuesto:** Creador (escena 19, adelantada) → Cuenta con roles → Obra ≠ Producto → Seguir + aviso de obra nueva (cierra R10) → Procedencia y "sin IA". Siempre con el mismo ritual: glosario, pruebas que fijan lo actual, expandir, contraer.

---

Lista de revisión (anexo I): ☑ dice qué no es · ☑ cada decisión tiene descartes · ☑ cada riesgo tiene respuesta · ☑ una persona nueva sabe dónde va un cambio · ☐ revisado como documento vivo con fecha de corte.
