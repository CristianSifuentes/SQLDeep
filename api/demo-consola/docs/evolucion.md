# Evolución de Musa

> Lo que Musa todavía **no es** y cómo llegar sin caos. Las decisiones (DC) y riesgos (R) citados están en [`../ARCHITECTURE.md`](../ARCHITECTURE.md).
> Regla común: cada paso generaliza de forma que lo de hoy sea el caso más simple; se fija con pruebas, se expande y se contrae.

## Hacia la plataforma (Farfetch, Artsper o una mezcla)

El salto no es técnico: de **tienda** (un vendedor, stock propio) a **plataforma** (tres partes: comprador, vendedor y Musa, que cobra comisión y servicios). Antes de construir: estación de Intención, ¿quién paga y por qué?

**Regla:** cada paso generaliza de forma que lo actual sea el caso más simple.

La numeración se movió: las escenas 20 y 21 se usaron para cerrar R18 (idempotencia) y R16 (pedidos sin sucursal), que bloqueaban un broker y una galería real. La 25 cerró R17 (estado por sub-pedido) y la 26, R15 (umbrales con moneda).

| Escena | Paso | El caso de hoy | Riesgo que cierra |
|---|---|---|---|
| 16 ✓ | `Dinero` con moneda (hecha; falta la conversión; los umbrales llegaron en la 26) | una sola moneda | R7 |
| 17 ✓ | Musa = **vendedor #1**; pedido → sub-pedidos por vendedor (hecha; el estado por sub-pedido llegó en la 25 y las liquidaciones en la 24) | un pedido con un solo sub-pedido | — |
| 21 ✓ | Pedidos **en línea** sin sucursal ni empleado, y reportes que no los pierden | todos los pedidos son de mostrador | R16 |
| 18 ✓ | **Ejemplar** y reserva (hecha; falta pasar la reserva a la base) | variante fungible = contador | R3 |
| 19 ✓ | **Creador** (artista, marca, editorial): hecha con G1 y G2 provisionales; falta que una Cuenta «reclame» su Creador | autor dentro del nombre | — |
| 22 ✓ | Curación (colecciones, exposiciones, tendencias) como **proyección de eventos**, en su propio módulo `Curacion/` | `AnaliticaVentas` | — |
| 23 ✓ | **Negociación** como célula nueva (hecha; el uso único entre pedidos llegó en la 29 y las piezas únicas en la 31) | cero rondas = precio de lista | — |
| 24 ✓ | Liquidaciones con bandeja de salida, aprobación humana, clave de idempotencia, mensajes muertos y libro mayor de solo agregar | no existe | R4 (para pagos) |
| 26 ✓ | **Umbrales por moneda**: Corporativo, envío y Lealtad dicen su moneda; sin la moneda la regla falla con nombre (faltan las tarifas en otras monedas, G11) | todo en USD = lo de siempre | R15 |
| 25 ✓ | **Estado por sub-pedido**: cada vendedor despacha lo suyo; `PedidoEnviado` sale con la última parte y la hormona nueva `SubPedidoEnviado` avisa cada una (falta cancelar o devolver una parte) | un pedido con un solo sub-pedido = enviar el pedido | R17 |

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
| G1 | ¿Cuenta, Cliente, Artista y Vendedor son una entidad o varias? | **Provisional (escena 19):** Cuenta con roles (DC12); un Creador no es una Cuenta |
| G2 | ¿Gombrich (autor), Marni (marca) y un ilustrador son el mismo concepto? | **Provisional (escena 19):** sí, `Creador`; el rol vive en la autoría (DC26) |
| G9 | ¿El piso del vendedor es por variante o por negociación? ¿Quién lo define en una galería? | Por negociación; lo define el vendedor |
| G10 | Si ya salió una parte del pedido, ¿se puede cancelar el resto? ¿Quién devuelve el dinero y quién absorbe el envío? | Abierta: no se cancela un pedido enviado en parte |
| G11 | ¿Quién define los umbrales y tarifas en cada moneda (o país), y cada cuánto se revisan? | Abierta: solo existen en USD; otra moneda falla con nombre |
| G12 | Si un pedido con precio acordado se cancela o se devuelve, ¿el cliente recupera ese precio? | Provisional: sí, mientras el acuerdo no venza |
| G13 | ¿Aceptar una oferta sobre una obra única la aparta para ese comprador? ¿Por cuánto tiempo tiene para pagar? | Provisional: sí, lo que dura el acuerdo (24 h) |
| G8 | ¿«Trata sobre» (Botero en «Botero - Obra Completa») es una relación del catálogo? | Abierta: no se carga |
| G3 | ¿"Sin IA" lo declara el artista, lo detecta un sistema o lo verifica la comunidad? | Procedencia con revisión humana (R11) |
| G4 | ¿El fan art es una obra derivada? ¿Se puede vender? | Relación "inspirada en" + política de derechos |
| G6 | ¿En qué moneda están los precios de Musa? Los CSV no lo dicen | USD (`Dinero.MonedaBase`), a confirmar |
| G7 | ¿Quién absorbe el descuento por tipo de cliente: Musa o el vendedor? | Musa; la comisión se calcula antes del descuento |
| G5 | "Colección" ya significa galería de portafolio, selección curada y temporada | Un nombre distinto por contexto |

**Tamaño justo:** una red social con los 100 clientes de Musa está vacía (arranque en frío). La v1 sería perfil de creador + portafolio + seguir + aviso de obra nueva + "comprar esta obra": la comunidad como embudo hacia el comercio. Los comentarios llegan después y con moderación y bloqueo desde el primer día; los retos, cuando haya comunidad; el feed con algoritmo, al final (primero cronológico, sin IA). Imágenes, miniaturas y CDN se compran.

**Orden propuesto:** Creador (escena 19, hecha) → Cuenta con roles → Obra ≠ Producto → Seguir + aviso de obra nueva (cierra R10) → Procedencia y "sin IA". Siempre con el mismo ritual: glosario, pruebas que fijan lo actual, expandir, contraer.

## Hacia lo distribuido (brokers, nube, streams)

Hoy todo vive en un proceso y el bus es un `Channel` en memoria. Fuera del proceso, varias verdades cómodas dejan de serlo:

| En proceso (hoy) | Distribuido |
|---|---|
| Cada evento llega **exactamente una vez** | **Al menos una vez**: los duplicados son normales (R18) |
| Llegan en el orden en que se publicaron | Orden solo dentro de una partición; la clave natural es `PedidoId` |
| Guardar el pedido y publicar el evento fallan juntos | Doble escritura: se guarda y el evento se pierde, o al revés (R4 → DC23) |
| El tipo C# es el contrato | El contrato es el JSON en el cable y su documento (DC25) |
| Un receptor que falla escribe en consola y el resto sigue | El mensaje se reintenta y, si no, va a la cola de mensajes muertos (R19) |
| `EsperarInactivoAsync` sabe cuándo terminó todo | No existe "inactivo": las pruebas esperan un resultado con tiempo límite |

**Lo que ya está listo:** `IBusDeEventos` es un puerto (cambiar a RabbitMQ, Azure Service Bus o Kafka es otro adaptador); las hormonas son `record` inmutables que solo crecen (DC8) y los receptores son tolerantes; cada receptor falla aislado; los contratos grabados y el proveedor simulado de la escena 15 sirven igual para eventos; Rx (escena 9) ya procesa flujos con ventanas y `Throttle`; la reserva atómica y su compensación (escena 18) son el patrón de una saga pequeña.

**Lo que falta, en orden (tamaño justo):**

1. ✓ **Sobre + idempotencia** (DC21 en parte, DC22): `EventoId` en cada hormona y una bandeja de entrada por receptor. Hecho en la escena 20, probado entregando cada evento dos veces.
2. ✓ **Bandeja de salida** (DC23): órdenes de pago (escena 24) y hormonas del bus (escena 27). El pedido y su hormona se guardan juntos; el relevo publica en orden, reintenta y manda a mensajes muertos.
3. ✓ **Reintentos y cola de mensajes muertos** (R19): pagos (24), publicación (27) y receptores (28). Lo pasajero se reintenta solo; lo venenoso queda por receptor hasta que una persona lo reintente. Lo que el receptor declara permanente va directo a muertos (escena 34).
4. ✓ **Recién entonces un broker** (escena 30): `BusRabbitMq` detrás de `IBusDeEventos`, con el mismo contrato que el bus en memoria; `MUSA_BUS` corre todo el demo sobre RabbitMQ. Notificaciones ya vive en su propio proceso (escena 32) y el relevo de la bandeja de salida corre solo. La bandeja de entrada compartida (escena 35) permite varias instancias. Falta, en la nube, un broker gestionado (DC24). Probado con **Testcontainers** (el repositorio ya usa Docker para SQL Server); en la nube, **LocalStack** o **Azurite** permiten ensayar sin costo.
5. ✓ **Contratos de eventos** (DC25, escena 33): `ContratoHormonas` escribe v1 explícito y lee v0 y v1; `docs/asyncapi.yaml`; grabaciones v0 (reales) y v1 (referencia) con pruebas, también contra RabbitMQ real.

**Streams públicos** (Wikimedia EventStreams, firehoses, cripto): son entes externos que **empujan** en vez de responder. Se tratan como en la escena 15: un adaptador los convierte en un `IObservable`, una capa anticorrupción los traduce y **nunca** entran al dominio ni al bus de Musa como vienen. Sirven para practicar volumen, ventanas y contrapresión, nunca con datos de clientes.

**Reglas de evolución de la comunicación:** agregar campos opcionales al final; nunca renombrar ni quitar; un cambio de **significado** es un evento **nuevo**, no una versión del viejo; los consumidores ignoran lo que no conocen; cada evento lleva su versión y se deja de publicar una versión solo cuando ningún consumidor la lee.
