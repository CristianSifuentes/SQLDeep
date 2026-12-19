# ARCHITECTURE.md · Musa demo en consola

> Folleto de entrada para quien herede este código. Dice qué es, qué **no** es, dónde va cada cambio, qué se decidió (y qué se descartó), qué riesgos se aceptaron y qué pruebas vigilan que todo siga cumpliendo lo prometido. Sigue la plantilla del anexo I del *Plan estratégico FDE v2*.
>
> Regla: este archivo se actualiza **en el mismo commit** que cambia la estructura. Una decisión que no está escrita no existe.

## Propósito

Mostrarle a un cliente, y en una entrevista técnica, que el código de una tienda online de arte puede **crecer sin reescribirse**. Usa las 9 tablas reales de la base Musa y recorre 42 escenas: los 11 conceptos de diseño (Alan Kay, OOP, SOLID, DI, async, paralelo, eventos, Rx, acoplamiento, composición) y las evoluciones reales (ventas por subdivisión, organigrama, variantes, un ente externo, dinero con moneda, Musa como vendedor #1, ejemplares con reserva atómica, creadores, receptores idempotentes, pedidos en línea, curación, negociación, liquidaciones, estado por sub-pedido, umbrales con moneda, bandeja de salida, mensajes muertos, acuerdo de uso único, un broker de verdad, negociar piezas únicas, un receptor en otro proceso, el contrato de las hormonas, fallas permanentes, la bandeja de entrada compartida, Notificaciones dependiendo solo del contrato, una fila por receptor, los puertos del lado de quien los usa, el envío por capacidades, un broker gestionado, Amazon SQS, la observabilidad).

**Criterio de éxito:** cada requerimiento nuevo **agrega** piezas y ajusta pocas; las pruebas escritas antes del cambio siguen en verde sin cambiar sus expectativas.

## Qué NO es

- **No es la API de Musa.** La API vive en [`../`](../README.md) con arquitectura celular (Kay entre células, Clean dentro; [D9](../docs/decisiones.md)). Este demo es el **laboratorio** donde se ensaya cada evolución antes de llevarla allá.
- **No escribe en la base de Musa.** Con `MUSA_CONN` solo hace `SELECT`. Pedidos, variantes, geografía y organigrama viven en memoria. La única escritura del demo es la bandeja de entrada compartida (escena 35), en su propia tabla y con su propia conexión (`MUSA_BANDEJA`), pensada para una base de mensajería aparte.
- **No es un marketplace (todavía).** El modelo ya conoce vendedores y sub-pedidos (escena 17), pero Musa es el único vendedor real, todo se cobra en la moneda base, el estado es del pedido entero y no hay liquidaciones. [`docs/evolucion.md`](docs/evolucion.md) dice cómo llegar sin caos.
- **No es una red social.** No hay cuentas, obras, publicaciones ni seguidores. [`docs/evolucion.md`](docs/evolucion.md) explica por qué se diseñaría **al lado** del comercio y no dentro.
- **No es distribuido (por defecto).** Un solo proceso y un bus en memoria. Con `MUSA_BUS=amqp://…` usa RabbitMQ (escena 30) y Notificaciones puede vivir en su propio proceso, `src/Musa.Notificaciones` (escena 32).
- **No es la fuente de verdad** de ningún dato: eso es la base Musa (`sqlserver/01_crear_tablas.sql`).

## Estilo y mapa de módulos

**Monolito en un solo proyecto, organizado por carpetas** (un organismo procariota: ver DC1).

| Carpeta | Responsabilidad | Puede depender de |
|---|---|---|
| `Dominio/` | Las células y sus reglas: `Pedido`, `Variante`, descuentos, cargos de envío, `Organigrama`, `Subdivision`, `Resultado`, y los **puertos** de salida (`IPasarelaEmail`, `IPasarelaWhatsApp`) | nada del demo: lo vigila `NucleoLimpioTests` |
| `Aplicacion/` | Casos de uso que orquestan sin calcular: `ServicioPedidos` | Dominio, contratos de Datos y Mensajeria |
| `Puertos/` | Las interfaces que el núcleo le pide al mundo (`ILectorCatalogo`, `IRepositorioPedidos`, los registros…), escena 38 | Dominio, Contratos |
| `Datos/` | Contratos de lectura (`ILectorCatalogo`, `ILectorVariantes`, `IRepositorioPedidos`…) y sus implementaciones en memoria o SQL Server | Dominio |
| `Mensajeria/` | El bus (`Channel`), las hormonas (`PedidoCreado`, `PedidoEnviado`, `SubPedidoEnviado`), las bandejas de entrada y de salida, y los receptores (Inventario, Notificaciones, Lealtad, Analítica) | Dominio, Datos |
| `Salida/` | **Adaptadores** de los puertos: consola para los avisos, `PaisesRestCountries` (anticorrupción), `BusRabbitMq` (el bus sobre un broker), los simuladores de pasarela y broker y `Contratos/` con las respuestas grabadas de entes externos | Dominio, `Ui`, `HttpClient` |
| `Curacion/` | Primer **contexto** de la plataforma con carpeta propia: proyecciones (`Tendencias`) y colecciones curadas. Solo lee | Dominio, Mensajería (las hormonas que escucha); lo vigila `CuracionTests` |
| `Liquidaciones/` | Segundo contexto con carpeta propia: pagar a los vendedores. Propone el sistema, firma una persona, paga una vuelta posterior (bandeja de salida), con clave de idempotencia, mensajes muertos y libro mayor de solo agregar | Dominio; nunca consola ni HTTP (lo vigila `LiquidacionTests`) |
| `Escenas/` | Una clase por escena (`IEscena`); se descubren por reflexión | todo |
| `Program.cs` | **Raíz de composición**: el único lugar que conoce clases concretas | todo |
| `src/Musa.Contratos/` | El lenguaje publicado: las hormonas, `Dinero` (vocabulario compartido), `ContratoHormonas` y las grabaciones v0/v1 | nada de Musa |
| `src/Musa.Plataforma/` | Infraestructura sin dominio: `IBusDeEventos`, `BusEnMemoria`, `BusRabbitMq`, reintentos, `FallaPermanente`, bandejas de entrada (memoria y SQL) y `Ui` | Musa.Contratos, RabbitMQ.Client, SqlClient |
| `src/Musa.Plataforma.ServiceBus/` | `BusServiceBus`: el bus sobre Azure Service Bus (emulador o real); tópico + suscripción por receptor, `DeliveryCount` y subcola de muertos nativos | Plataforma, Contratos, Azure.Messaging.ServiceBus |
| `src/Musa.Plataforma.Sqs/` | `BusSqs`: el bus sobre Amazon SQS, con SNS para el abanico (AWS, LocalStack) o sin él (ElasticMQ: abanico por nombre de cola) | Plataforma, Contratos, AWSSDK.SQS, AWSSDK.SimpleNotificationService |
| `src/Musa.Notificaciones/` | Notificaciones en su propio proceso, con su propio modelo (`Destinatario`), su copia de los datos de referencia y su receptor (`AvisosDePedido`) | **solo** Musa.Contratos y Musa.Plataforma (vigilado) |
| `tests/Musa.Demo.Tests/` | Funciones de aptitud | el demo |
| `tests/Musa.Demo.IntegracionTests/` | El contrato de `IBusDeEventos`, corrido contra el bus en memoria y contra RabbitMQ real (Testcontainers; se salta sin Docker) | el demo, Testcontainers |

```mermaid
flowchart LR
    U[Persona en consola] --> P[Program.cs<br/>raíz de composición]
    P --> E[Escenas 1–24]
    E --> S[ServicioPedidos]
    S --> D[Pedido · la célula]
    S --> L[(ILectorCatalogo<br/>ILectorVariantes<br/>memoria o SQL solo lectura)]
    S -- PedidoCreado / PedidoEnviado --> B{{Bus · Channel}}
    B --> I[Inventario]
    B --> N[Notificaciones]
    B --> Y[Lealtad]
    B --> A[Analítica]
    B --> C[Curación]
    L[Liquidaciones] -- orden de pago con clave --> PP[(Pasarela de pagos)]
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
| **Umbral** | Monto de negocio (umbral o cargo fijo) definido **por moneda** por una persona; sin la moneda, falla con nombre | un `Dinero` convertido al tipo de cambio del día; un porcentaje (no tiene moneda) |
| **Moneda base** | La moneda en que Musa fija sus precios. Supuesto provisional: USD (G6) | la moneda del país del cliente |
| **Vendedor** | Quien vende: Musa (#1) o, mañana, una galería o boutique. Tiene una tasa de comisión | `Sucursal`, que es un local de Musa |
| **Sub-pedido** | La parte de un pedido que corresponde a un vendedor. El cliente paga un pedido; cada vendedor ve y envía su sub-pedido | un pedido aparte por vendedor |
| **Comisión** | Lo que Musa cobra por cada venta de otro vendedor; lo demás se **liquida** al vendedor | descuento |
| **Bandeja de entrada** | Lo que cada receptor recuerda de los eventos que ya procesó (por `EventoId`), para no repetir su efecto | deduplicar por contenido |
| **Proyección** | Una vista calculada escuchando hechos (más vendidos, tendencias). No es la fuente de verdad: se puede tirar y reconstruir | una columna `EsBestseller` |
| **Colección curada** | Selección editorial con autor y fechas; guarda solo IDs. Si es **patrocinada**, se etiqueta | una categoría |
| **Negociación** | Célula con turnos, sin retroceder, tope de rondas y vencimiento; el piso del vendedor se valida pero nunca se expone | un descuento |
| **Acuerdo de precio** | Lo que sale de una negociación aceptada: precio para un cliente y una variante, con vencimiento; el pedido lo guarda como foto | el precio de lista |
| **Liquidación** | Lo que se le paga a un vendedor por lo despachado, menos la comisión. Propuesta → Aprobada (por una persona) → Pagada | la comisión |
| **Bandeja de salida** | Lo que hay que enviar afuera, guardado en el mismo paso que el cambio que lo origina, y enviado después | publicar en el mismo paso |
| **Clave de idempotencia** | Identificador estable de una orden ante la pasarela: reintentar con ella nunca paga dos veces | el id de la transferencia |
| **Caso más simple** | Regla de evolución: generalizar para que lo de hoy sea el caso trivial del modelo nuevo | caso especial con `if` |
| **Creador** | Quien hizo algo: artista, autor, marca o editorial (G2). Sin tipo fijo | `Cuenta` (Gombrich nunca tendrá una); `Vendedor` (quien vende) |
| **Autoría** | La relación producto–creador–rol. El rol vive aquí, no en la persona: Frida Kahlo es autora **y** artista de su diario | una columna `CreadorId` en Productos |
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
| DC2 | Filas reales de Musa en memoria; SQL solo lectura | Datos inventados (pierde credibilidad); escribir en la base (riesgo) | se necesita persistir pedidos (la primera escritura llegó con la escena 35: solo la bandeja de entrada, en su propia base) |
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
| DC26 | `Creador` + `Autoria(producto, creador, rol)`; las autorías se cargan como **datos revisados**, nunca extraídas de los nombres; lo que no se sabe queda sin registrar | `CreadorId` en Productos (un solo creador y un solo rol); partir los nombres por el guion (convierte «Obra Completa» en autor) | se confirma G2 o se decide G8 |
| DC27 | Sucursal y empleado pasan a opcionales con la regla **los dos o ninguno** (mostrador / en línea); los reportes usan LEFT JOIN y una fila "en línea" | Moverlos ya al sub-pedido de Musa (sin necesidad hoy); dejarlos NOT NULL con un "empleado web" ficticio (datos falsos) | un mismo pedido mezcla mostrador y en línea |
| DC28 | La curación es un **módulo que solo lee**: proyecciones desde hormonas y colecciones con IDs y fechas; lo patrocinado se etiqueta | Columnas `EsBestseller`/`EsRecomendado`/`Orden` en Productos; calcular "más vendidos" con consultas en vivo sobre Pedidos | la curación necesita datos que no viajan en ninguna hormona |
| DC29 | La negociación es una **célula aparte** que produce un `AcuerdoDePrecio`; el pedido lo valida (`AgregarAcordado`) y guarda el precio como foto, con `NegociacionId` para auditar | Un campo `Descuento` editable en la línea; negociar dentro del pedido | — (las piezas únicas llegaron en la escena 31, DC36) |
| DC31 | **Estado por sub-pedido**: `SubPedido.Estado` (opcional, al final, con los mismos estados); el pedido pasa a `Enviado` cuando salió la última parte y `Enviar()` despacha lo que falte. Lo parcial se avisa con una hormona **nueva**, `SubPedidoEnviado`; `PedidoEnviado` conserva su significado. La liquidación mira el estado del sub-pedido | Un estado nuevo `EnviadoParcial` en `EstadoPedido` (rompe a quien hace `switch`); publicar `PedidoEnviado` por cada parte (cambia su significado y descuenta inventario de más); pedidos separados por vendedor | llegan devoluciones o cancelaciones por parte (G10) |
| DC32 | **Umbrales por moneda** (`Umbral`): cada umbral o monto fijo dice su moneda y se define por moneda; un porcentaje no tiene moneda (cuerpo por defecto en `IReglaDescuento.Calcular(Dinero)`). Constructores públicos sin cambios; otra moneda entra por `ConUmbral` | Convertir al tipo de cambio del día (umbral que oscila y con centavos); un `if (moneda == "USD")` en cada regla; cambiar la firma `Calcular(decimal)` de golpe | el negocio pide umbrales por país en vez de por moneda |
| DC33 | **Reintentos y mensajes muertos por receptor**: `PoliticaDeReintentos` (opcional en el bus, por defecto un intento: lo de siempre; en Program.cs, 3 con espera creciente). Si se rinde, `MensajeMuerto` con el evento entero y el motivo, solo para ese receptor; `ReintentarAsync` es una acción humana y pasa por la bandeja de entrada | Reintentar para siempre; descartar tras N fallas; una sola cola de muertos para todos los receptores (se perdería quién falló) | el bus pasa a un broker con DLQ nativa |
| DC34 | **Uso único del acuerdo** fuera de la célula: `ServicioAcuerdos` lo toma con `IRegistroAcuerdos` (atómico) antes de `AgregarAcordado`, compensa si el pedido lo rechaza y lo libera si el pedido se cancela (G12 provisional). En SQL, `UPDATE AcuerdosDePrecio … WHERE PedidoID IS NULL` con `@@ROWCOUNT = 1` | Validarlo en el pedido (no ve los demás); `SELECT` y luego `INSERT`; índice UNIQUE filtrado en `DetallePedidos` (bloquearía la liberación al cancelar) | G12 se cierra con «no se recupera» (entonces el índice basta) |
| DC35 | **RabbitMQ como adaptador** de `IBusDeEventos`, elegido en la raíz de composición con `MUSA_BUS`. Sobre en `MessageId`/`Type`, exchange topic, una cola quorum por receptor y tipo, confirmaciones del publicador; reintentos contados por el adaptador (copia con `musa-entrega` a la cola de ESE receptor) y dead-letter exchange al rendirse | Contar con `x-delivery-count` del broker (no llegó en RabbitMQ 4 con AMQP 0.9.1 en las pruebas); `requeue` infinito; un exchange por receptor; Service Bus primero (necesita cuenta en la nube) | un receptor vive en otro proceso o la carga pide particionar |
| DC36 | **Negociar no aparta; aceptar sí**, y en ese orden: `ServicioPiezaNegociada` aparta la obra (reserva atómica, por la vigencia del acuerdo) ANTES de aceptar; si ya no está, no acepta y la negociación sigue abierta; si la célula no acepta, suelta la obra. `Pedido.AgregarEjemplarAcordado` junta las reglas del ejemplar y del acuerdo | Apartar al abrir la negociación (exclusividad gratis por una oferta baja); aceptar y luego intentar apartar (se promete algo ya vendido); poner la disponibilidad dentro de `Negociacion` | G13 se responde con otro plazo o sin apartado |
| DC37 | **Mudar una célula, no reescribirla**: Notificaciones corre en `src/Musa.Notificaciones` (Generic Host + un `BackgroundService`) con el MISMO nombre de receptor, así que comparte la cola y el broker reparte (consumidores en competencia). El relevo de la bandeja de salida corre solo (`PeriodicTimer`, cada 5 s) cuando hay broker | Un servicio nuevo con su propio modelo de Notificaciones; HTTP entre procesos; depender de que alguien cree un pedido para vaciar la bandeja | dos instancias de un receptor (la bandeja de entrada pasa a una tabla compartida) |
| DC38 | **El receptor dice qué pasó; la política decide**: `FallaPermanente` (lanzada por quien conoce el dominio, p. ej. Notificaciones con un cliente inexistente) y `PoliticaDeReintentos.EsPermanente` (opcional, al final; sin él, todo se reintenta como antes). Los dos buses usan `Reintenta(ex, intento)` | Clasificar por tipo de excepción del runtime (`InvalidOperationException` es pasajera en un lado y permanente en otro); que el receptor decida reintentar; reintentar todo | aparecen fallas que solo un humano puede clasificar (entonces: muertos con etiqueta) |
| DC39 | **Bandeja de entrada compartida** detrás de `IBandejaDeEntrada` (asíncrona): `BandejaDeEntradaSql` con PK `(Receptor, EventoId)`; el `INSERT` es el árbitro (error 2627 = duplicado). Su propia conexión y tabla; la de memoria sigue siendo el caso más simple | Bandeja en memoria por instancia (no ve los duplicados de las otras); Redis sin persistencia; `SELECT` y luego `INSERT` | el efecto vive en la misma base (entonces: misma transacción que el `INSERT`) |
| DC40 | **Lo que se comparte entre procesos es el contrato**: `Musa.Contratos` (sin dependencias) y `Musa.Plataforma` (sin dominio); `Musa.Notificaciones` tiene su propio modelo y datos de referencia y no referencia el demo. Dos receptores que avisan (demo en proceso y servicio) hasta estrangular el del demo. `DependenciasEntreProcesosTests` vigila las referencias | Referenciar el proyecto del monolito «para reusar una clase»; una sola biblioteca «Comun» con todo; copiar las hormonas en cada servicio sin pruebas de contrato | otro equipo o lenguaje consume las hormonas (entonces: publicar el contrato como paquete o esquema) |
| DC41 | **Una fila por receptor** en `BusEnMemoria`: la central solo reparte; cada receptor atiende su `Channel` en orden, de a una. El orden se garantiza por receptor (también entre tipos), no entre receptores. `pendientes` cuenta entregas | Una sola fila (un reintento detiene a todos); reintentar en paralelo dentro de un receptor (rompe su orden); una fila por tipo (rompe el orden de un receptor que escucha varios) | R21: las filas son ilimitadas, sin contrapresión |
| DC42 | **Puertos en `Puertos/`** (namespace propio): las interfaces que el núcleo necesita viven con quien las usa; `Datos/` solo las implementa; la raíz de composición y las escenas eligen la implementación | Dejarlas en `Datos/` (R2); repartirlas en `Aplicacion/` (Mensajería y Curación también las usan); un proyecto aparte (no hay un segundo consumidor fuera del demo) | otro proceso necesita los mismos puertos |
| DC43 | **Reglas por capacidad**: `ContextoEnvio.Tiene(Capacidad.X)`; `CapacidadesPorCategoria` (dato de referencia, `DeHoy` por defecto en el cotizador, inyectable) | Ids de categoría dentro de cada regla (R6); un `bool EsFragil` en `Producto` (cambia el catálogo de 9 tablas); capacidades por producto desde ya (no hay datos para eso) | aparece un producto frágil en una categoría que no lo es (entonces: capacidades por variante) |
| DC44 | **Azure Service Bus como broker gestionado**, en un proyecto aparte (`Musa.Plataforma.ServiceBus`): tópico, suscripción por receptor filtrada por `Subject`, `DeliveryCount` y subcola de muertos nativos. Probado con el emulador oficial; la cadena real va en `dotnet user-secrets` o en el entorno (`MUSA_SERVICEBUS`) | Meter el SDK de Azure en `Musa.Plataforma` (todos lo cargarían); colas en vez de tópicos (sin abanico); contar intentos a mano como en RabbitMQ | se mide en Azure real (límites del emulador: 10 conexiones, sin persistencia) |
| DC45 | **Amazon SQS como transporte** en un proyecto aparte (`Musa.Plataforma.Sqs`): una cola por receptor y tipo con su cola de muertos; abanico con SNS (filtro por tipo, entrega cruda) o, sin SNS, por nombre de cola; reintentos con `ApproximateReceiveCount` y visibilidad. ElasticMQ (sin cuenta) para probar; LocalStack y AWS en sus ramas, con credenciales que nunca pasan por el código | LocalStack sin cuenta (ya exige un token); colas FIFO desde ya (otro paso, si el orden estricto importa); contar intentos a mano | se necesita orden estricto por receptor (FIFO) |
| DC46 | **Trazas con `System.Diagnostics.Activity`** (la base de OpenTelemetry), sin paquetes nuevos: `Trazas` en la plataforma, nombres `messaging.*`, `traceparent` en los encabezados de cada transporte y guardado con cada hormona de la bandeja de salida. Sin oyente no cuesta nada | Un log con un id copiado a mano; la traza dentro del cuerpo del contrato; OpenTelemetry con exportador desde ya (otro paso, otra descarga) | se elige dónde mirar las trazas (colector OTLP, Jaeger, el panel de Aspire) |
| DC30 | Liquidar: el sistema propone (solo lo despachado, solo lo del vendedor), una **persona** firma, aprobar y encolar son un solo paso y el pago ocurre en una **vuelta posterior** con **clave de idempotencia**; tras 3 fallas, **mensajes muertos**; el libro mayor **solo agrega** | Pagar en el mismo paso que se aprueba; reintentar sin clave; corregir saldos con UPDATE | cambia el proveedor de pagos o su forma de idempotencia |
| DC21 | Cada hormona viaja en un **sobre**: `EventoId` (escena 20), el nombre y la versión del contrato en el transporte (`Type`/`musa-tipo`, `musa-version`, escena 33), `OcurrioEn` en el cuerpo y el contexto de traza W3C (`traceparent`) en los encabezados (escena 42) | Usar el nombre del tipo .NET como contrato; confiar en el id que ponga el broker; la traza dentro del cuerpo | se adopta CloudEvents completo |
| DC22 | **Receptores idempotentes** con bandeja de entrada (los `EventoId` ya procesados, por receptor), aplicada por el bus antes de cada receptor; si el receptor falla, el id se olvida para reintentar (escena 20) | Suponer que no hay duplicados; confiar en un "exactamente una vez" del broker | — |
| DC23 | **Bandeja de salida transaccional** (outbox). Órdenes de pago (escena 24) y hormonas del bus (escena 27): el repositorio guarda el pedido y sus hormonas juntos; el relevo publica en orden de llegada, se detiene en la primera que no sale y tras 3 intentos la manda a mensajes muertos. «Al menos una vez» + bandeja de entrada (DC22) = un efecto | Guardar y luego publicar (doble escritura); transacción distribuida (2PC) entre la base y el broker | el relevo se vuelve cuello de botella (particionar por agregado o CDC) |
| DC24 *(en parte)* | **Escalera del broker** (RabbitMQ, escena 30; gestionado: Azure Service Bus con su emulador, escena 40): en proceso → outbox en proceso → broker gestionado (cola o tópico) cuando un receptor viva en otro proceso → streaming (Kafka) solo si se necesita reproducir la historia o alto volumen | Kafka o microservicios desde el inicio (desarrollo orientado al currículum) | el feed social se separa (DC13) |
| DC25 | El contrato de cada hormona es **explícito** (`ContratoHormonas`): v1 escrito campo por campo, camelCase, sin propiedades calculadas, nombre estable en `Type` (`musa.pedido.creado`) y `musa-version`; documentado en `docs/asyncapi.yaml`; lector tolerante que entiende v0 (grabado de la escena 30) y v1 e ignora lo desconocido; el escritor debe producir `hormona-*.v1.json` byte a byte (escena 33) | Tipos C# compartidos como único contrato (v0: `Item1`/`Item2`, `TotalConMoneda` de regalo); versionar renombrando campos; cambiar la routing key | un consumidor externo pide otro formato (Avro, CloudEvents) |
| DC10 *(abierta)* | Atributos de variante: ¿JSON en una columna o tabla `VarianteAtributos`? | Columnas fijas por atributo | al implementar facetas tipo Farfetch |
| DC11 *(propuesta)* | La red social es otro conjunto de contextos, unido al comercio por **un solo puente**: `Obra` ↔ `Producto` | Modelarla dentro del dominio de comercio (contadores de "me gusta" en `Productos`, `Cliente` con 60 columnas) | el puente necesita más de una relación |
| DC12 *(propuesta)* | **Cuenta con roles**; cada `Cliente` actual es una cuenta con rol comprador y Musa, una cuenta organización | Tablas separadas `Artistas`, `Seguidores`, `Vendedores` para la misma persona | el glosario G1 se cierra distinto |
| DC13 *(propuesta)* | El feed y las tendencias son **proyecciones** de eventos y el primer candidato a mitosis (D9) | Calcular el feed con joins al leer; separar Pedidos primero | el feed no escala dentro del monolito |

El ritual de cada evolución (escenas 12–14): **glosario → fijar lo actual con pruebas → expandir → cambiar lecturas → contraer**. En git se ve así: `1d8ed03` (pruebas) antes de `4626a0a` (variantes).

## Riesgos conocidos

| # | Riesgo | Severidad | Frecuencia | Respuesta |
|---|---|---|---|---|
| R1 | ~~`Dominio/Notificador.cs` escribía en consola (`Ui.Info`)~~ | — | — | **Resuelto** (DC14): puertos en el dominio, adaptadores en `Salida/`. Commits `a605191` (deuda registrada) → el siguiente (deuda pagada) |
| R2 | ~~Los contratos (`ILector…`) viven en `Datos/`, junto a sus implementaciones~~ | — | — | **Resuelto** (escena 38, DC42): las 9 interfaces viven en `Puertos/`; `Datos/` solo implementa; Aplicación, Mensajería, Curación y Liquidaciones no referencian `Datos/` (vigilado) |
| R3 | Asignar algo único (un id, un ejemplar) con "leer y luego escribir" | Alta con piezas únicas | — | **Mitigado** para ejemplares (escena 18, DC20): reserva atómica probada con 200 compradores concurrentes. El id del pedido en memoria es atómico (`Interlocked`); en la base, `IDENTITY` |
| R4 | ~~Publicar la hormona no es parte de la transacción del pedido~~ | — | — | **Resuelto** (escenas 24 y 27, DC23): pagos y hormonas pasan por la bandeja de salida |
| R5 | `ServicioPedidos` lee todos los clientes y variantes para usar uno | Media | Crece con el catálogo | Mitigar con lecturas por id al usar catálogos grandes |
| R6 | ~~`Envio.cs` decide por ids de categoría (`[1, 2, 5]`)~~ | — | — | **Resuelto** (escena 39, DC43): las reglas preguntan `Tiene(Capacidad.Fragil)`; qué categoría la tiene es un dato (`CapacidadesPorCategoria`, hoy los mismos ids en un solo lugar; mañana la tabla `CategoriaCapacidades`) |
| R7 | ~~Montos como `decimal` sin moneda~~ | — | — | **Resuelto** (escena 16, DC18): `Dinero`, `Pedido.Moneda`, `PedidoCreado.Moneda`; Lealtad y Analítica ya no mezclan monedas. Falta convertir: necesita tipo de cambio |
| R15 | ~~Umbrales y montos fijos en moneda base implícita~~ | — | — | **Resuelto** (escena 26, DC32): `Umbral` por moneda en Corporativo, envío y Lealtad; sin la moneda, la regla falla con nombre. Pendiente: las tarifas en otras monedas (G11) y `PromoMalHecha`, el anti-ejemplo, sigue con su $500 suelto |
| R8 | `BusEnMemoria` no se detiene y `EsperarInactivoAsync` consulta cada 20 ms | Baja | — | Aceptado en el demo |
| R9 | Datos contradictorios: el óleo "original" tiene stock 399 | — | — | **Pregunta abierta** para el cliente, no un `if` |
| R16 | ~~`Pedidos.SucursalID` y `EmpleadoID` NOT NULL~~ | — | — | **Resuelto** (escena 21, DC27): pedidos en línea sin sucursal ni empleado; el riesgo real eran los INNER JOIN de los reportes. Pendiente: el envío en línea sale del país del vendedor |
| R17 | ~~El estado es del pedido entero~~ | — | — | **Resuelto** (escena 25, DC31): cada sub-pedido tiene su estado; el del pedido se deriva y `PedidoEnviado` sale una vez, con la última parte. Pendiente: cancelar o devolver una parte (reembolso parcial, G10) |
| R12 | Un proveedor cambia su esquema sin avisar | Media | **Ocurrió** el 2026-12-19: REST Countries retiró la v3.1 | **Mitigado** (escena 15): lector tolerante + contrato grabado + `Resultado.Falla` con el código del proveedor |
| R13 | Límite de uso del proveedor (`429`) o caída prolongada | Media | Media | **Mitigar**: caché con vencimiento, circuit breaker y degradación decidida por el negocio según la criticidad |
| R14 | Datos personales enviados a un tercero (o a una API de práctica) | Alta | Baja | **Resolver antes**: solo los datos mínimos; las APIs de práctica nunca reciben datos de clientes |
| R18 | ~~Receptores no idempotentes~~ | — | — | **Resuelto** en proceso (escena 20, DC22): el mismo hecho dos veces produce un solo efecto. Con un broker, la bandeja se guarda en la misma transacción que el efecto |
| R19 | ~~Si un receptor falla, el evento se pierde para ese receptor~~ | — | — | **Resuelto** (escenas 24, 27 y 28, DC33): pagos, publicación y receptores tienen reintentos y mensajes muertos. Lo permanente ya no se reintenta (escena 34, DC38). Los reintentos en memoria ya no detienen la fila (escena 37, DC41: una fila por receptor) |
| R20 | ~~Los eventos no tienen identidad ni hora: no se pueden deduplicar, ordenar ni trazar~~ | — | — | **Resuelto** (escenas 20 y 42): `EventoId`, `OcurrioEn` y el `traceparent` W3C en los encabezados de cada transporte. Pendiente: SQS (en su rama) y un exportador de OpenTelemetry |
| R21 | El canal es ilimitado (`CreateUnbounded`): sin contrapresión si un receptor se atrasa | Baja hoy | — | Canal acotado o broker |
| R10 | `Notificaciones` avisa por **todos** los canales en **cada** evento | Alta con volumen social (spam) | Baja hoy | Preferencias, avisos en la app y resumen antes del primer "seguir" |
| R11 | Un detector de IA marca como generada la obra de un artista humano (autoinmunidad) | Alta: rompe la confianza de la comunidad | — | Procedencia como declaración + evidencia + revisión humana; nunca un booleano automático |

## Funciones de aptitud

| Propiedad que protege | Cómo se mide | Umbral | Estado |
|---|---|---|---|
| Lo que ya funcionaba sigue funcionando | `ComportamientoActualTests` (escenas 1, 2, 4, 8, 11, 13) | 100 % en verde, sin cambiar expectativas | ✓ automatizada |
| Variantes sanas | `VarianteTests`: id y SKU únicos, ninguna huérfana, el id viejo vive, evento viejo entendido | 100 % | ✓ automatizada |
| Un receptor en otro proceso recibe una vez | `ProcesoRemotoTests`: lanza `Musa.Notificaciones` como proceso aparte contra RabbitMQ en un contenedor, publica el mismo evento dos veces → un aviso, el duplicado ignorado; `RelevoBandejaDeSalidaTests`: el relevo vacía la bandeja cuando el broker vuelve y apagarlo no pierde nada | 1 efecto, 0 perdidos | ✓ automatizada (la de procesos necesita Docker) |
| El broker se comporta como el bus en memoria | `ContratoDelBus`: las mismas 5 pruebas (sobre, abanico, duplicado, pasajero, venenoso) contra `BusEnMemoria`, RabbitMQ 4, el emulador de Azure Service Bus y ElasticMQ (SQS), en contenedores | 6 pruebas × 4 transportes | ✓ automatizada (necesita Docker; LocalStack además tu `LOCALSTACK_AUTH_TOKEN`) |
| Las 40 escenas corren completas | `dotnet run -- --todas` sin excepciones | 0 errores | ◐ manual |
| Núcleo limpio | `NucleoLimpioTests`: firmas **e IL** de `Dominio/` sin `Datos`, `Mensajeria`, `Escenas`, `Aplicacion`, `Salida`, `Ui`, `Console`, SQL, DI ni `System.Net.Http` | 0 referencias, deuda conocida vacía | ✓ automatizada |
| El contrato de cada proveedor no cambió | `EnteExternoTests`: respuestas **grabadas** en `Salida/Contratos/` pasadas por el adaptador real | 100 % | ✓ automatizada |
| La caída de un proveedor no rompe Musa | caído, lento, 503, JSON roto y forma desconocida son `Resultado`; con respaldo, la respuesta llega igual | 0 excepciones | ✓ automatizada |
| Nunca un doble pago | `LiquidacionTests`: la pasarela transfiere y no responde; el reintento con la misma clave no paga dos veces; correr la vuelta dos veces no paga dos veces | 0 | ✓ automatizada |
| Nada se paga sin firma | `LiquidacionTests`: "sistema" o vacío no aprueba; no se marca pagada una propuesta; aprobar no llama a la pasarela | 0 | ✓ automatizada |
| Una obra única nunca está en dos pedidos activos | `EjemplarTests`: 2, 50 y 200 compradores concurrentes → 1 ganador; edición de 5 con 50 → 5 ganadores distintos; vencimiento, confirmación y compensación | 0 dobles ventas | ✓ automatizada |
| Nunca se suman monedas distintas | `DineroTests`: la suma mixta lanza; el pedido rechaza otra moneda; Analítica separa totales; Lealtad no da puntos sin tipo de cambio | 0 | ✓ automatizada |
| Una pieza única negociada nunca se promete dos veces | `PiezaNegociadaTests`: caracterización (la célula negocia sin saber de disponibilidad); aceptar aparta por la vigencia del acuerdo; vendida antes → no se acepta y sigue abierta; la célula no acepta → la obra se suelta; aceptar dos veces no suelta; 100 compradores de lista contra la aceptación → 1 dueño; acuerdo y reserva vencen juntos | 0 obras prometidas dos veces | ✓ automatizada |
| Un precio acordado se usa una vez | `AcuerdoUnicoTests`: caracterización (el pedido no ve los demás pedidos); 2 y 200 pedidos a la vez → 1 ganador; rechazo del pedido → acuerdo libre; cancelar libera, enviar no | 0 usos dobles | ✓ automatizada |
| Una negociación respeta sus reglas | `NegociacionTests`: turnos, no retroceder, piso validado y no expuesto (reflexión), tope de rondas, vencimiento, acuerdo ajeno/vencido/repetido rechazado | 100 % | ✓ automatizada |
| La curación solo lee y es desechable | `CuracionTests`: `Curacion/` no depende de servicios, repositorios, bus ni consola (IL); reconstruida desde los pedidos da lo mismo que en vivo; un envío duplicado no infla el ranking | 0 dependencias de escritura | ✓ automatizada |
| Ningún pedido desaparece de un reporte | `PedidoEnLineaTests`: la suma del reporte por sucursal es la suma de los pedidos, con pedidos en línea | 0 de diferencia | ✓ automatizada |
| Ni un centavo se pierde entre vendedores | `VendedorTests`: la suma de los sub-pedidos es el subtotal; comisión + liquidación = subtotal, también con redondeo | 0 de diferencia | ✓ automatizada |
| Un vendedor solo ve lo suyo | `VendedorTests`: `SubPedidoDe` devuelve solo las líneas del vendedor | 0 líneas ajenas | ◐ en el dominio; falta en la API y en los datos |
| Cada vendedor despacha lo suyo sin romper a nadie | `EstadoSubPedidoTests`: caracterización del envío entero (un solo cambio de estado, un solo `PedidoEnviado`); con una parte enviada el pedido sigue en proceso y no acepta cambios; `PedidoEnviado` sale una vez y al final; la galería se liquida cuando sale lo suyo | 100 % | ✓ automatizada |
| Ningún umbral se compara en la escala equivocada | `UmbralesTests`: caracterización de los bordes (2,000 · 500 · 15/25/40/10); en USD el camino con `Dinero` da lo mismo que el `decimal`; 2,500 CLP contra el umbral en USD falla; con el umbral en CLP funciona | 0 comparaciones entre monedas | ✓ automatizada |
| Recibir dos veces el mismo evento no cambia nada | `IdempotenciaTests`: sin bandeja el stock baja 4 (el problema, fijado); con bandeja baja 2; 100 entregas simultáneas procesan una | 0 efectos duplicados | ✓ automatizada |
| Una categoría nueva no exige tocar reglas | `CapacidadesTests`: caracterización de las 8 categorías; una categoría inventada se vuelve frágil con un dato; con el dato vacío, la Pintura no paga embalaje (la regla ya no mira ids) | 0 ids en las reglas | ✓ automatizada |
| Los puertos viven del lado de quien los usa | `PuertosTests`: caracterización (solo interfaces de `Datos/`); después, los consumidores no referencian `Datos/`, `Datos/` no declara interfaces, cada puerto tiene implementación y los puertos no conocen `Datos/` ni `Salida/` | 0 referencias | ✓ automatizada |
| Un receptor lento no detiene a los demás | `FilaPorReceptorTests`: caracterización (orden por receptor, también con un reintento) y Analítica termina sus 10 hormonas en menos de 1 s mientras Facturación espera 2 s para reintentar (con el bus anterior: 2014 ms); `EsperarInactivo` espera a la fila más lenta | < 1 s | ✓ automatizada |
| Cada proceso depende solo del contrato | `DependenciasEntreProcesosTests` (metadatos de los ensamblados): Contratos → nada; Plataforma → Contratos; Notificaciones → Contratos + Plataforma; `NucleoLimpioTests` prohíbe Plataforma y RabbitMQ en el dominio | 0 referencias al demo | ✓ automatizada |
| Varias instancias de un receptor, un solo efecto | `BandejaCompartidaTests` (unitaria: con bandejas separadas el duplicado da 2 efectos, con una compartida 1) e integración contra SQL Server de prueba: el duplicado choca con la clave; 50 a la vez → 1; dos procesos `Musa.Notificaciones` compitiendo por la cola → 1 aviso | 1 efecto | ✓ automatizada (la de SQL y procesos necesita Docker) |
| Lo permanente no gasta reintentos | `FallasPermanentesTests` (caracterización: sin criterio, 3 intentos) y el contrato del bus en los dos transportes: con criterio, una `FallaPermanente` muere al primer intento y un timeout se sigue reintentando | 1 intento | ✓ automatizada |
| Un pedido se sigue de punta a punta | `ObservabilidadTests` (crear → publicar → cada receptor en una sola traza; lo que publica el relevo después sigue en la traza del pedido; reintentos como eventos; el muerto guarda su `traceparent`) y `TrazasEntreProcesosTests` (RabbitMQ, Service Bus y otro proceso con la misma traza) | 1 traza por pedido | ✓ automatizada |
| Ningún evento se pierde en silencio | `LiquidacionTests`, `BandejaDeSalidaTests` y `MensajesMuertosTests`: pagos, publicación y receptores; lo pasajero se reintenta solo, lo venenoso queda muerto solo para su receptor, reintentar lo procesa una vez | 0 perdidos | ✓ automatizada |
| Los eventos de ayer se siguen entendiendo | `ContratoHormonasTests`: v0 grabado y v1 se leen igual; el escritor produce v1 byte a byte; un v2 con campos nuevos se lee; lo obligatorio que falta o con tipo equivocado → `JsonException`; `MensajesViejosTests`: un v0 en la cola de RabbitMQ real lo lee el consumidor nuevo | 100 % | ✓ automatizada |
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
| Reaccionar a una venta (puntos, reporte, recomendación) | receptor nuevo + `bus.Suscribir`; si es una vista para recomendar, en `Curacion/` | no |
| Una colección o exposición nueva | filas de `Coleccion` (IDs y fechas) | no |
| Pagar con otro proveedor | adaptador nuevo de `IPasarelaPagos` en `Salida/`, con su forma de idempotencia | no |
| Un país con subdivisiones | filas en `GeografiaEnMemoria` | no |
| Un formato o edición de un producto | filas en `VariantesEnMemoria` | no |
| Devoluciones en N días | mensaje nuevo en `Pedido` + hormona nueva | sí: un estado nuevo en `EstadoPedido` |
| Una galería como vendedora | escena 17 + R16 en [`docs/evolucion.md`](docs/evolucion.md) | sí: es un salto de modelo |
| Un receptor en otro proceso (broker) | Hecho para Notificaciones (escena 32), y con varias instancias: la bandeja de entrada compartida en SQL (escena 35, `MUSA_BANDEJA`) | no |
| Una escena nueva | clase `IEscena` en `Escenas/` | no (se descubre sola) |

## Evolución

El camino hacia lo que Musa todavía **no es** vive aparte, para que este archivo se lea como un folleto: [`docs/evolucion.md`](docs/evolucion.md).
El recorrido completo, de lo más abstracto a lo más concreto, está en el [mapa mental](docs/mapa-mental.md).

- **Hacia la plataforma** (Farfetch, Artsper): escenas 16–22, con las 16, 17 y 18 hechas.
- **Hacia la red social** (Cara, Artfol, DeviantArt, Behance, Artisteo): otra especie; se diseña al lado del comercio (DC11–DC13).
- **Hacia lo distribuido** (brokers, nube, streams): qué deja de ser cierto fuera del proceso y en qué orden prepararse (DC21–DC25, R18–R21).

---

Lista de revisión (anexo I): ☑ dice qué no es · ☑ cada decisión tiene descartes · ☑ cada riesgo tiene respuesta · ☑ una persona nueva sabe dónde va un cambio · ☐ revisado como documento vivo con fecha de corte.
