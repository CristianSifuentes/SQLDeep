# ARCHITECTURE.md · Musa demo en consola

> Folleto de entrada para quien herede este código. Dice qué es, qué **no** es, dónde va cada cambio, qué se decidió (y qué se descartó), qué riesgos se aceptaron y qué pruebas vigilan que todo siga cumpliendo lo prometido. Sigue la plantilla del anexo I del *Plan estratégico FDE v2*.
>
> Regla: este archivo se actualiza **en el mismo commit** que cambia la estructura. Una decisión que no está escrita no existe.

## Propósito

Mostrarle a un cliente, y en una entrevista técnica, que el código de una tienda online de arte puede **crecer sin reescribirse**. Usa las 9 tablas reales de la base Musa y recorre 14 escenas: los 11 conceptos de diseño (Alan Kay, OOP, SOLID, DI, async, paralelo, eventos, Rx, acoplamiento, composición) y tres evoluciones reales (ventas por subdivisión, organigrama, variantes).

**Criterio de éxito:** cada requerimiento nuevo **agrega** piezas y ajusta pocas; las pruebas escritas antes del cambio siguen en verde sin cambiar sus expectativas.

## Qué NO es

- **No es la API de Musa.** La API vive en [`../`](../README.md) con arquitectura celular (Kay entre células, Clean dentro; [D9](../docs/decisiones.md)). Este demo es el **laboratorio** donde se ensaya cada evolución antes de llevarla allá.
- **No escribe en la base.** Con `MUSA_CONN` solo hace `SELECT`. Pedidos, variantes, geografía y organigrama viven en memoria.
- **No es un marketplace (todavía).** Hay un solo vendedor (Musa), una sola moneda implícita y stock contable. La sección *Hacia la plataforma* dice cómo llegar sin caos.
- **No es la fuente de verdad** de ningún dato: eso es la base Musa (`sqlserver/01_crear_tablas.sql`).

## Estilo y mapa de módulos

**Monolito en un solo proyecto, organizado por carpetas** (un organismo procariota: ver DC1).

| Carpeta | Responsabilidad | Puede depender de |
|---|---|---|
| `Dominio/` | Las células y sus reglas: `Pedido`, `Variante`, descuentos, cargos de envío, `Organigrama`, `Subdivision`, `Resultado` | nada del demo (ver riesgo R1) |
| `Aplicacion/` | Casos de uso que orquestan sin calcular: `ServicioPedidos` | Dominio, contratos de Datos y Mensajeria |
| `Datos/` | Contratos de lectura (`ILectorCatalogo`, `ILectorVariantes`, `IRepositorioPedidos`…) y sus implementaciones en memoria o SQL Server | Dominio |
| `Mensajeria/` | El bus (`Channel`), las hormonas (`PedidoCreado`, `PedidoEnviado`) y los receptores (Inventario, Notificaciones, Lealtad, Analítica) | Dominio, Datos |
| `Escenas/` | Una clase por escena (`IEscena`); se descubren por reflexión | todo |
| `Program.cs` | **Raíz de composición**: el único lugar que conoce clases concretas | todo |
| `tests/Musa.Demo.Tests/` | Funciones de aptitud | el demo |

```mermaid
flowchart LR
    U[Persona en consola] --> P[Program.cs<br/>raíz de composición]
    P --> E[Escenas 1–14]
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
| **Ejemplar** *(después)* | Una unidad física concreta (foto 7/25) | variante |
| **Subdivisión** | Región en Chile, provincia en Ecuador (ISO 3166-2). El cliente dijo "estado" | estado |
| **Caso más simple** | Regla de evolución: generalizar para que lo de hoy sea el caso trivial del modelo nuevo | caso especial con `if` |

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
| DC10 *(abierta)* | Atributos de variante: ¿JSON en una columna o tabla `VarianteAtributos`? | Columnas fijas por atributo | al implementar facetas tipo Farfetch |

El ritual de cada evolución (escenas 12–14): **glosario → fijar lo actual con pruebas → expandir → cambiar lecturas → contraer**. En git se ve así: `1d8ed03` (pruebas) antes de `4626a0a` (variantes).

## Riesgos conocidos

| # | Riesgo | Severidad | Frecuencia | Respuesta |
|---|---|---|---|---|
| R1 | `Dominio/Notificador.cs` escribe en consola (`Ui.Info`): el núcleo depende de la interfaz | Media | Siempre | **Aceptado** en el demo; resolver antes de llevarlo a la API |
| R2 | Los contratos (`ILector…`) viven en `Datos/`, junto a sus implementaciones | Baja | Siempre | Aceptado; en la API viven en `Application` (D2) |
| R3 | `SiguienteId()` y `GuardarAsync()` están separados: dos ventas simultáneas pueden tomar el mismo id | Alta con piezas únicas | Baja hoy | **Resolver** antes de vender ejemplares con varios usuarios |
| R4 | Publicar la hormona no es parte de la transacción del pedido | Alta con dinero de terceros | Media | **Resolver** con bandeja de salida (*outbox*) antes de liquidar a vendedores |
| R5 | `ServicioPedidos` lee todos los clientes y variantes para usar uno | Media | Crece con el catálogo | Mitigar con lecturas por id al usar catálogos grandes |
| R6 | `Envio.cs` decide por ids de categoría (`[1, 2, 5]`) | Media | Crece con la taxonomía | Mitigar: reglas por capacidad (`Tiene("fragil")`) |
| R7 | Montos como `decimal` sin moneda | Alta al vender en € o MXN | Baja hoy | Tipo `Dinero(Monto, Moneda)` antes del primer vendedor extranjero |
| R8 | `BusEnMemoria` no se detiene y `EsperarInactivoAsync` consulta cada 20 ms | Baja | — | Aceptado en el demo |
| R9 | Datos contradictorios: el óleo "original" tiene stock 399 | — | — | **Pregunta abierta** para el cliente, no un `if` |

## Funciones de aptitud

| Propiedad que protege | Cómo se mide | Umbral | Estado |
|---|---|---|---|
| Lo que ya funcionaba sigue funcionando | `ComportamientoActualTests` (escenas 1, 2, 4, 8, 11, 13) | 100 % en verde, sin cambiar expectativas | ✓ automatizada |
| Variantes sanas | `VarianteTests`: id y SKU únicos, ninguna huérfana, el id viejo vive, evento viejo entendido | 100 % | ✓ automatizada |
| Las 14 escenas corren completas | `dotnet run -- --todas` sin excepciones | 0 errores | ◐ manual |
| Núcleo limpio | `Dominio/` no referencia `Datos`, `Mensajeria`, `Escenas` ni `Ui` | 0 referencias | ✗ pendiente; hoy falla por R1 |
| Una obra única nunca está en dos pedidos activos | prueba de concurrencia sobre `Ejemplar` | 0 | ✗ llega con el ejemplar |
| Nunca se suman monedas distintas | pruebas de `Dinero` | 0 | ✗ llega con R7 |

## Dónde iría un cambio

| Si piden… | Va en | Toca algo existente |
|---|---|---|
| Un descuento nuevo por tipo de cliente | clase `IReglaDescuento` + 1 línea en `Program.cs` | no |
| Un cargo de envío nuevo (prueba en casa, seguro) | clase `ICargoEnvio` + 1 línea | no |
| Un canal de aviso nuevo (SMS) | subclase de `Notificador` + 1 línea | no |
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
| 15 | `Dinero` con moneda | una sola moneda | R7 |
| 16 | Musa = **vendedor #1**; pedido → sub-pedidos por vendedor | un pedido con un solo sub-pedido | — |
| 17 | **Ejemplar** y reserva | variante fungible = contador | R3 |
| 18 | **Creador** (artista, marca, editorial) | autor dentro del nombre | — |
| 19 | Curación (colecciones, exposiciones, tendencias) como **proyección de eventos** | `AnaliticaVentas` | — |
| 20 | **Negociación** como célula nueva | cero rondas = precio de lista | — |
| 21 | Liquidaciones con bandeja de salida y aprobación humana | no existe | R4 |

Contextos destino (módulos de un monolito, como en D9; mitosis solo si un equipo lo justifica): **Catálogo · Vendedores · Comercial · Pedidos · Pagos y liquidaciones · Logística · Curación**. Cada uno escribe solo en sus tablas; los demás se enteran por hormonas. Pagos, búsqueda y traducciones se **compran** antes de construirse.

---

Lista de revisión (anexo I): ☑ dice qué no es · ☑ cada decisión tiene descartes · ☑ cada riesgo tiene respuesta · ☑ una persona nueva sabe dónde va un cambio · ☐ revisado como documento vivo con fecha de corte.
