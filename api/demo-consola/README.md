# Musa · demo en consola de código mantenible y evolutivo

> Arquitectura, decisiones, riesgos y dónde va cada cambio: [`ARCHITECTURE.md`](ARCHITECTURE.md). Hacia dónde puede crecer (plataforma, red social, distribuido): [`docs/evolucion.md`](docs/evolucion.md).
> **Lo que falta:** [`docs/pendientes.md`](docs/pendientes.md), de lo que decide el negocio a lo que solo puede correr el dueño de las cuentas.
> **Para aprender rápido sin perder contexto:** el [mapa mental](docs/mapa-mental.md) baja las 41 escenas (la 40 y la 41 en ramas propias) en seis niveles, de la forma de pensar (células, hormonas, el caso más simple) hasta los proyectos, las tablas y las pruebas. Versión visual e interactiva: [Mapa mental de Musa](https://claude.ai/artifact/PyBm1djdGxRgKkn7Q6T7N8) (privada; se comparte desde su menú).

Demo para mostrarle a un cliente cómo una tienda online de arte puede crecer sin reescribirse.
Usa las **9 tablas de Musa** y recorre **11 conceptos**, uno por escena. La escena 12 muestra cómo entra un requerimiento nuevo, la 13 recorre un organigrama con recursividad, la 14 introduce variantes (formatos, ediciones, y mañana tallas) sin dejar de vender lo que ya se vende la 15 habla con un ente externo que no controlamos la 16 le pone moneda al dinero la 17 convierte a Musa en el vendedor #1 de una futura plataforma la 18 garantiza que una obra única nunca se venda dos veces la 19 registra quién creó cada cosa sin inventarlo la 20 hace que un evento repetido no produzca dos efectos la 21 abre los pedidos en línea sin que desaparezcan de los reportes la 22 calcula lo que se recomienda sin escribirlo en el producto la 23 negocia precios con una célula nueva y la 24 le paga a los vendedores sin pagar dos veces ni sin firma.

```bash
dotnet run --project src/Musa.Demo              # menú interactivo
dotnet run --project src/Musa.Demo -- --todas   # las 42 escenas seguidas
dotnet run --project src/Musa.Demo -- --escena 8
dotnet test                                     # funciones de aptitud + el contrato del bus (la parte de RabbitMQ necesita Docker; sin él se salta)
```

El mismo demo sobre un broker de verdad (escena 30):

```bash
docker run -d --rm --name musa-rabbit -p 5672:5672 rabbitmq:4-management
MUSA_BUS=amqp://guest:guest@localhost:5672 dotnet run --project src/Musa.Demo -- --todas
```

Y con Notificaciones en su propio proceso (escena 32), en dos terminales:

```bash
MUSA_BUS=amqp://guest:guest@localhost:5672 dotnet run --project src/Musa.Notificaciones
MUSA_BUS=amqp://guest:guest@localhost:5672 MUSA_RECEPTORES_REMOTOS=Notificaciones dotnet run --project src/Musa.Demo -- --escena 8
```

Por defecto usa filas **reales** copiadas de la base Musa, guardadas en memoria. También puede leer la base real (**solo SELECT**: nunca inserta, actualiza ni borra):

```bash
export MUSA_CONN="Server=localhost,1433;Database=Musa;User Id=sa;Password=***;TrustServerCertificate=True"
```

## Escenas

| # | Concepto | Qué se ve en Musa | Archivo clave |
|---|---|---|---|
| 1 | Alan Kay: células y mensajes | `Pedido` acepta o rechaza mensajes (`AgregarLinea`, `Enviar`, `Cancelar`) | `Dominio/Pedido.cs` |
| 2 | OOP (4 pilares) | Descuento por `TiposCliente` sin `if`/`switch` | `Dominio/Descuentos.cs` |
| 3 | Interfaz vs. clase abstracta | `IReglaDescuento` vs. `Notificador` (Template Method) | `Dominio/Notificador.cs` |
| 4 | SOLID | VIP agregado sin tocar nada; `PromoMalHecha` viola Liskov | `Escenas/E04_Solid.cs` |
| 5 | Inyección de dependencias | Singleton / Scoped / Transient con Ids visibles | `Program.cs` |
| 6 | async/await, WhenAll, cancelación | Carga de los 7 catálogos en serie vs. a la vez | `Escenas/E06_Asincronia.cs` |
| 7 | Asíncrono vs. paralelo | `Parallel.For` sobre 1 M líneas de detalle (CPU) | `Escenas/E07_Paralelismo.cs` |
| 8 | Eventos y bus | `PedidoCreado` → Notificaciones, `PedidoEnviado` → Inventario | `Mensajeria/` |
| 9 | Rx.NET | Ventas en vivo (`Where`, `Buffer`, `Scan`) y buscador con `Throttle` | `Escenas/E09_Reactiva.cs` |
| 10 | Bajo acoplamiento, alta cohesión | Programa de lealtad agregado con 1 línea | `Escenas/E10_Acoplamiento.cs` |
| 11 | Composición sobre herencia | Costo de envío armado con 5 piezas `ICargoEnvio` | `Dominio/Envio.cs` |
| 12 | **Llega un requerimiento nuevo** | Ventas por "estado" (región en Chile, provincia en Ecuador): glosario, mapeo de ciudades, foto en el pedido, célula de Analítica y el diff | `Escenas/E12_RequerimientoNuevo.cs` |
| 13 | **Organigrama y recursividad** | `Empleados.JefeID` propuesto: dibujar el árbol, descendientes, ruta hacia arriba con un `while`, ventas por rama y rechazo de ciclos | `Dominio/Organigrama.cs` |
| 42 | **Observabilidad** | Un pedido con el broker caído, seguido de punta a punta: una traza desde «crear pedido» hasta cada receptor, aunque el relevo publique después; el `traceparent` cruza RabbitMQ, Service Bus y otro proceso | `src/Musa.Plataforma/Trazas.cs` |
| 41 | **Amazon SQS** | El mismo bus sobre SQS: con SNS (AWS, LocalStack) o sin él (ElasticMQ, abanico por nombre de cola); el contrato pasa 6 de 6 contra ElasticMQ y todo el demo corre encima | `src/Musa.Plataforma.Sqs/` |
| 40 | **Azure Service Bus** | El mismo bus sobre un broker gestionado: entregas contadas y subcola de muertos nativas; el contrato pasa 6 de 6 contra el emulador oficial; todo el demo corre encima | `src/Musa.Plataforma.ServiceBus/` |
| 39 | **El envío por capacidades** | `EmbalajeFragil` pregunta «¿es frágil?», no «¿es la categoría 1, 2 o 5?»; una categoría nueva se vuelve frágil con un dato | `Dominio/Capacidades.cs` |
| 38 | **Los puertos, del lado de quien los usa** | Las 9 interfaces salen de `Datos/` a `Puertos/`; el núcleo deja de mirar la carpeta de la base; solo cambiaron `using` | `Puertos/Puertos.cs` |
| 37 | **Una fila por receptor** | Facturación espera 1 s para reintentar y Analítica termina igual en menos de medio segundo; cada receptor conserva su orden | `src/Musa.Plataforma/Bus.cs` |
| 36 | **Solo el contrato** | `Musa.Contratos` (hormonas, `Dinero`, formato) y `Musa.Plataforma` (transporte, bandejas); Notificaciones ya no referencia el demo y tiene su propio modelo; una prueba lo vigila | `src/Musa.Contratos/`, `src/Musa.Plataforma/` |
| 35 | **Bandeja de entrada compartida** | Con una bandeja por instancia, el duplicado da 2 efectos; con una tabla compartida (PK `(Receptor, EventoId)`), 1. Probado con SQL Server de prueba y dos procesos de Notificaciones | `Datos/BandejaDeEntradaSql.cs` |
| 34 | **Fallas permanentes** | Un cliente que no existe no aparece al tercer intento: Notificaciones lanza `FallaPermanente` y, con criterio, va directo a muertos; un timeout se sigue reintentando | `Mensajeria/FallaPermanente.cs` |
| 33 | **El contrato de las hormonas** | v0 (grabado de la escena 30) viajaba con `Item1`/`Item2` y una propiedad calculada; v1 se escribe a mano, se documenta en AsyncAPI y el lector entiende las dos versiones, también en una cola de RabbitMQ real | `Salida/ContratoHormonas.cs`, `docs/asyncapi.yaml` |
| 32 | **Un receptor en otro proceso** | Notificaciones vive en `src/Musa.Notificaciones` (Generic Host); misma cola, mismo código; probado lanzando el proceso de verdad contra RabbitMQ; el relevo de la bandeja de salida corre solo | `src/Musa.Notificaciones/ReceptorRemoto.cs` |
| 31 | **Negociar una pieza única** | Negociar no aparta la obra; aceptar sí, y primero se aparta: si se vendió mientras negociaban, no se acepta y la negociación sigue abierta; 100 compradores de lista contra la aceptación → 1 dueño | `Aplicacion/ServicioPiezaNegociada.cs` |
| 30 | **Un broker de verdad** | `BusRabbitMq` detrás de `IBusDeEventos`; el mismo contrato (5 pruebas) pasa contra el bus en memoria y contra RabbitMQ 4 en un contenedor; con `MUSA_BUS` las 30 escenas corren sobre RabbitMQ | `Salida/BusRabbitMq.cs` |
| 29 | **Acuerdo de uso único** | El mismo precio acordado entraba en dos pedidos: cada pedido solo se ve a sí mismo. `ServicioAcuerdos` lo toma de forma atómica (200 pedidos a la vez → 1), lo suelta si el pedido lo rechaza y lo libera al cancelar | `Aplicacion/ServicioAcuerdos.cs` |
| 28 | **Mensajes muertos** | Lo pasajero se reintenta solo con espera creciente; un `PedidoCreado` de un cliente inexistente queda muerto solo para Notificaciones; una persona arregla Facturación y lo reintenta sin segunda factura | `Mensajeria/Bus.cs` (`PoliticaDeReintentos`) |
| 27 | **Bandeja de salida** | Con el broker caído, «guardar y luego publicar» deja un pedido sin aviso. Ahora la hormona se guarda con el pedido y un relevo la publica en orden; si la confirmación se pierde, se republica y la bandeja de entrada la ignora; tras 3 fallas, mensajes muertos | `Mensajeria/BandejaDeSalida.cs` |
| 26 | **Umbrales con moneda** | «10 % desde 2,000» eran dólares sin decirlo: 64,000 CLP daban 6,400 CLP de descuento. `Umbral` por moneda; un porcentaje no tiene moneda; sin la moneda, la regla falla con nombre | `Dominio/Umbral.cs` |
| 25 | **Estado por sub-pedido** | La galería despacha el lunes y Musa el viernes: el pedido sigue en proceso, no acepta cambios, la galería ya se puede liquidar y `PedidoEnviado` sale una sola vez, con la última parte | `Dominio/Pedido.cs` (`EnviarSubPedido`) |
| 24 | **Liquidaciones** | El sistema propone, una persona firma, el pago ocurre después con clave de idempotencia (la pasarela transfiere y no responde: el reintento no paga dos veces), mensajes muertos y libro mayor de solo agregar | `Liquidaciones/ServicioLiquidaciones.cs` |
| 23 | **Negociación** | Una célula con turnos, sin retroceder, tope de rondas, vencimiento y un piso que se valida sin revelarse; el acuerdo entra al pedido como foto | `Dominio/Negociacion.cs` |
| 22 | **Curación como proyección** | «Más vendidos» se calcula escuchando hormonas y se puede tirar y reconstruir; las colecciones guardan IDs y fechas; lo patrocinado se etiqueta | `Curacion/Tendencias.cs` |
| 21 | **Pedidos en línea** | Sucursal y empleado van juntos o no va ninguno; un INNER JOIN haría desaparecer los pedidos en línea de los reportes sin ningún error (R16) | `Aplicacion/ReporteVentasPorSucursal.cs` |
| 20 | **Receptores idempotentes** | Con «al menos una vez», el mismo hecho llega dos veces. Sin bandeja de entrada el stock baja 4 en vez de 2; con ella, un solo efecto (R18) | `Mensajeria/BandejaDeEntrada.cs` |
| 19 | **Creador** | El autor vive dentro del nombre («Modos de Ver - John Berger»); en «Botero - Obra Completa» Botero es el tema, no el autor. Autorías como datos revisados, con el rol en la relación | `Dominio/Creador.cs` |
| 18 | **Ejemplar y reserva** | Un contador dice cuántas quedan; un ejemplar dice cuál. 200 compradores a la vez por una obra única: la reserva ingenua la vende varias veces, la atómica una sola | `Aplicacion/ServicioEjemplares.cs` |
| 17 | **Musa, vendedor #1** | De tienda a plataforma: todo lo existente es del vendedor #1; un pedido con una galería se ve como dos sub-pedidos, con comisión y lo que se liquida | `Dominio/Vendedor.cs` |
| 16 | **Dinero con moneda** | `Dinero` se niega a sumar USD con CLP (bug: lanza); un pedido en CLP rechaza una variante en USD (negocio: `Resultado`); Lealtad y Analítica dejan de mezclar monedas | `Dominio/Dinero.cs` |
| 15 | **Llega un ente externo** | REST Countries retiró la v3.1 mientras preparábamos la escena: puerto en nuestro idioma, adaptador anticorrupción, contrato grabado, proveedor caído y respaldo con datos importados | `Salida/PaisesRestCountries.cs` |
| 14 | **Llega la variante** | El producto es la idea, la variante es lo que se vende: A4/A3, original/lámina. La pieza única hereda el id del producto; nada de lo anterior cambia | `Dominio/Variante.cs` |

## Cómo se relacionan las 9 tablas con el código

| Tabla | En el código |
|---|---|
| Paises, Sucursales, Empleados, TiposCliente, Clientes, Categorias, Productos | `record` inmutables, leídos con `ILectorCatalogo` |
| Pedidos + DetallePedidos | `Pedido` (la célula) + `DetallePedido`. Viven solo en memoria y siguen desde el #201 (Musa ya tiene 200) |
| *Variantes* (propuesta) | `Variante` + `ILectorVariantes`. En memoria: la base aún no tiene la tabla (escena 14) |

Como en el ejercicio 39, `DetallePedido.PrecioUnitario` guarda el precio **del momento de la venta**, no el `Productos.Precio` actual.

## Escena 12: cómo entró el requerimiento "ventas por estado"

Primero se aplicaron las estaciones de Intención, Descubrimiento y Auditoría del Plan estratégico FDE v2:

- **Glosario.** Ni Chile ni Ecuador tienen estados. Chile se divide en regiones y Ecuador en provincias, así que en el código el concepto se llama `Subdivision` (ISO 3166-2).
- **Definición.** ¿La venta cuenta por sucursal, por cliente o por dirección de envío? Las dos sucursales de Chile están en Santiago: por sucursal saldría **una sola región**.
- **Datos.** `Ciudad` es texto libre y "Santiago" existe en Chile y en Panamá, por eso el mapeo usa **(país, ciudad)**. El histórico se aproxima con la ciudad actual del cliente y se marca como aproximado.
- **Foto.** `Pedido.SubdivisionEnvioId` se guarda al crear el pedido, igual que `PrecioUnitario`. Si el cliente se muda, la venta no se mueve.
- **"Solo Ecuador y Chile" es dato.** Un país sin subdivisiones cargadas cae en `AgruparPorPais`. Para sumar Perú se cargan filas; no hay deploy.

La geografía vive en memoria (`GeografiaEnMemoria`) porque la base Musa no tiene tabla `Subdivisiones` y el demo nunca escribe en ella.

## Escena 13: organigrama y recursividad

- **El dato que falta.** Musa no tiene jerarquías: ninguna tabla tiene una FK hacia sí misma. La propuesta es `Empleados.JefeID → Empleados.EmpleadoID`, una lista de adyacencia donde cada fila solo conoce a su jefe directo.
- **Árbol regional.** Cada sucursal tiene 2 empleados, así que por sucursal el árbol tendría un solo nivel. Se arma con los empleados reales de Argentina, Chile y Ecuador, más un puesto nuevo, la Dirección Regional (#1001), que no existe en Musa.
- **Auditoría.** Siete nombres aparecen con dos `EmpleadoID` y dos cargos distintos, por ejemplo Carlos García #1 Gerente y #21 Vendedor Senior. El árbol usa IDs, nunca nombres.
- **Recursión donde hay ramas** (dibujar, descendientes, `SumarRama`). **Un `while` donde hay una cadena** (`Ancestros`, `Ruta`).
- **Invariante.** `Organigrama.Crear` rechaza jefes inexistentes (la FK), a quien se reporta a sí mismo (un CHECK) y los ciclos. Sin esa guardia la recursión no termina, y un `StackOverflowException` no se puede atrapar en .NET.
- **Puente a SQL.** Caso base ↔ miembro ancla, llamada recursiva ↔ miembro recursivo, `nivel + 1` ↔ columna `Nivel`, guardia ↔ `MAXRECURSION`. La CTE completa queda como práctica en SQLDeep.

`OrganigramaEnMemoria` vive en memoria aunque se use `MUSA_CONN`: la base no tiene `JefeID` y el demo nunca escribe en ella.

## Escena 14: llega la variante

La pregunta de fondo: si mañana Musa quiere vender como Farfetch (tallas, marcas, temporadas) **sin dejar de vender arte**, ¿qué tan preparado está el código para cambiar de forma controlada?

- **Auditoría.** Musa ya escondía variantes en el nombre: «Bloc de Acuarela 300 g **A4**», «Lienzo con Bastidor **50x70**», «Postales Ilustradas **x20**». Además, `UQ_Detalle_Pedido_Producto` y `Pedido.AgregarLinea` juntaban por producto: el A4 y el A3 no podían ir en el mismo pedido.
- **Pregunta para el cliente.** El «Óleo Atardecer en los Andes», firmado, tiene stock 399 y la categoría dice "obras originales". ¿Originales o reproducciones? Si son ambas, son **variantes de la misma obra**. Lo decide el cliente, no un `if`.
- **La decisión clave.** La variante por defecto **hereda el id del producto** (variante 22 = producto 22). Por eso las escenas 1–13, el inventario y los pedidos 1–200 no cambian ni un número.
- **La membrana.** `Pedido.AgregarLinea(Producto)` sigue existiendo y se traduce a `AgregarLinea(Variante.Unica(producto))`.
- **El evento.** `PedidoEnviado` gana `Variantes` como campo opcional al final; `Lineas` no se renombra ni se quita. `Inventario` es un lector tolerante: entiende el evento viejo y el nuevo.
- **La base**, en dos despliegues (expandir y contraer): crear `Variantes` → rellenar con `VarianteID = ProductoID` → `DetallePedidos.VarianteID` con nulos → desplegar el código → `NOT NULL` y `UNIQUE (PedidoID, VarianteID)`, quitar `Productos.Precio` y `Stock`.
- **Fuera de alcance, escrito.** Una foto numerada 7/25 no es una variante sino un *ejemplar*. Los atributos como JSON o como tabla `VarianteAtributos` es una decisión abierta.

### Cómo se hizo el cambio (el orden importa)

1. `tests/Musa.Demo.Tests/ComportamientoActualTests.cs`: 14 pruebas de caracterización escritas **antes** de tocar el dominio, con los números reales de las escenas (45.98, 873.97, 206.50…).
2. El cambio. Solo una de esas pruebas cambió su **armado** (el servicio recibe `ILectorVariantes`); ninguna expectativa cambió.
3. `VarianteTests.cs`: lo nuevo (dos formatos = dos líneas, foto de la variante, inventario por variante, evento viejo) y las invariantes de datos (id y SKU únicos, ninguna variante huérfana, el id viejo sigue vivo).

La invariante «ninguna variante huérfana» no es teórica: la primera versión creaba variantes del lienzo #23, que no está en la muestra en memoria. La escena lo mostró y la prueba quedó para que no vuelva a pasar.

## Escena 15: llega un ente externo

Al preparar la escena, el proveedor elegido cambió sin avisar: `GET https://restcountries.com/v3.1/alpha/cl` respondió `301` hacia un JSON con `"code": "countries.version_deprecated"`. La v5 exige cuenta y API key, con 1.000 peticiones al mes en el plan gratuito. Es el riesgo R12 del `ARCHITECTURE.md`, ocurriendo de verdad.

- **Puerto en nuestro idioma** (`Dominio/FuentePaises.cs`): `DatosPais` usa `Continente` con los valores de la tabla Paises, no la `subregion` del proveedor.
- **Adaptador anticorrupción** (`Salida/PaisesRestCountries.cs`): lee solo lo que necesita, traduce «South America» a «América del Sur» y convierte caída, lentitud, HTTP 503, JSON roto, forma desconocida o deprecación en `Resultado.Falla`. Nunca inventa lo que no sabe traducir.
- **Contratos grabados** (`Salida/Contratos/`): la deprecación, grabada byte a byte, y el formato v3.1, **reconstruido** y marcado como tal porque ya no se puede grabar. Se incrustan en el ensamblado: escena y pruebas corren sin red.
- **Resiliencia en el borde** (`Program.cs`): `AddHttpClient<PaisesRestCountries>(…).AddStandardResilienceHandler()`. Con `MUSA_PAISES_EN_VIVO=1` la escena llama al proveedor real y obtiene la misma respuesta que el contrato grabado.
- **Tamaño justo (DC17)**: la fuente oficial es `PaisesImportados` (tabla Paises + monedas ISO 4217), con cero llamadas externas. `PaisesConRespaldo` muestra cómo un proveedor opcional cae sin que Musa lo note.
- **Pruebas** (`EnteExternoTests`): contrato grabado, traducción, glosario que no se inventa, campo nuevo ignorado, cinco fallas como `Resultado`, cancelación respetada, respaldo y datos importados.

La v5 queda para cuando haya una cuenta: la API key va en una variable de entorno o en `dotnet user-secrets`, nunca en el código, y se graba una respuesta real antes de escribir su traducción.

## Escena 16: dinero con moneda

Cierra R7. Un `decimal` guarda la cantidad pero no la moneda, y el compilador deja sumar dólares con pesos.

- **Auditoría.** La base guarda `Productos.Precio`, `Pedidos.Total` y `DetallePedidos.PrecioUnitario` sin columna de moneda. El código tenía montos sin moneda en el pedido, las variantes, los descuentos, el envío, Lealtad, Analítica y `Ui` ("$").
- **Pregunta abierta G6.** ¿En qué moneda están los precios de Musa? Los CSV no lo dicen. Supuesto provisional, escrito en un solo lugar: `Dinero.MonedaBase = "USD"`.
- **Dos fallas, dos respuestas.** Sumar `10 USD + 10 CLP` es un error de programación: **lanza**. Que un pedido en CLP reciba una variante en USD es una regla de negocio: la membrana responde **`Resultado`**.
- **Caso más simple.** `Pedido`, `Variante` y `PedidoCreado` reciben `Moneda` opcional y al final. Todo lo de hoy queda en la moneda base, y las escenas 1–15 no cambian ni un número; el aviso al cliente sigue diciendo "$873.97".
- **Receptores tolerantes.** Un evento sin moneda está en la base. Lealtad no regala puntos en otra moneda ("1 punto cada 100" siempre quiso decir 100 en la base) y Analítica abre un total por moneda.
- **El orden de los commits.** `32df48a` fijó primero lo que hacían los tres receptores con un evento sin moneda; luego vino el cambio. De esas pruebas solo cambió la *forma* de un total (de `decimal` a `Dinero`), no su valor.
- **Lo que no resuelve.** Convertir. Para eso hace falta un tipo de cambio (un ente externo, escena 15) congelado como foto de la venta (DC17). Los umbrales fijos quedaron en moneda base implícita (R15, resuelto en la escena 26).

## Escena 17: Musa, vendedor #1

El salto de tienda a plataforma (Farfetch, Artsper) sin reescribir el pedido.

- **Caso más simple.** Musa es el vendedor #1. `Variante.VendedorId` y `DetallePedido.VendedorId` llegan opcionales y al final, con Musa por defecto. Todo lo que existe le pertenece y no cambia de significado.
- **Sub-pedido.** El cliente paga **un** pedido; `Pedido.SubPedidos` lo agrupa por vendedor. Hoy, todo pedido tiene un solo sub-pedido, el de Musa, por el total de siempre. `SubPedidoDe(vendedor)` solo devuelve lo de ese vendedor.
- **Comisión: el nuevo modelo de negocio.** Una tienda gana por margen; una plataforma, por comisión. `Vendedor.ComisionSobre(subtotal)`, y comisión + lo que se liquida suma exactamente el subtotal, también con redondeo.
- **Ejemplo marcado como tal.** La "Galería Cerro Alegre", su comisión del 20 % y su xilografía enmarcada son de ejemplo. Lo real llegaría por un alta de vendedores.
- **Lo que no decide.** G7 (¿quién absorbe el descuento?), R16 (`SucursalID` y `EmpleadoID` obligatorios en `Pedidos`), R17 (estado por sub-pedido) y R4 (liquidar mueve dinero de terceros: bandeja de salida y aprobación humana).
- **Sin pruebas de caracterización nuevas.** Las 57 anteriores ya cubrían lo que este paso toca, y siguen en verde sin cambios.

## Escena 18: ejemplar y reserva

La invariante más delicada del arte: una obra única nunca está en dos pedidos activos.

- **Un contador no es una cosa.** Para un bloc da igual cuál de las 180 unidades se lleva el cliente; para una foto firmada 3/5 o un original, no. `Ejemplar` es la unidad física concreta, y solo las variantes `PorEjemplar` se venden así. Lo de siempre sigue siendo fungible.
- **Dos garantías distintas.** El pedido sabe que no tiene la 3/5 dos veces (`AgregarEjemplar`). Que **nadie más** la tenga lo garantiza la reserva, que es **atómica** (compare-and-set en `ReservasEnMemoria`). En SQL Server sería un `UPDATE` condicional que solo vale con `@@ROWCOUNT = 1`, nunca un `SELECT` seguido de un `UPDATE`.
- **La carrera, en vivo.** 200 compradores a la vez por la acuarela única: la reserva ingenua (lee, espera lo que tarda un viaje a la base, escribe) tiene varios ganadores; la atómica, uno. La edición de 5 tiene exactamente 5 ganadores distintos.
- **Vencimiento y compensación.** Un carrito abandonado libera la reserva a los 15 minutos; confirmar la venta la vuelve permanente; si el pedido rechaza el ejemplar (por ejemplo, otra moneda), la reserva se libera. El tiempo se simula con `RelojManual`, un `TimeProvider`.
- **Ejemplos marcados.** La acuarela original y la edición de 5 de la foto no son datos de Musa. Son ejemplos.

## Escena 19: creador

Quién hizo cada cosa, sin inventarlo. Es el puente entre el comercio y una futura red social.

- **Auditoría con filas reales.** Los autores viven dentro del nombre: «La Historia del Arte - **Gombrich**», «Modos de Ver - **John Berger**», «El Diario de **Frida Kahlo**». Y «**Botero** - Obra Completa» es la trampa: Botero va antes del guion y es el **tema** del libro, no su autor. La regla «lo que va después del guion es el autor» registraría a «Obra Completa» como autor.
- **Decisiones provisionales.** G2: autor, artista, marca y editorial son el mismo concepto, `Creador`, y el **rol vive en la autoría**, no en la persona (Frida Kahlo es autora y artista de su diario). G1: la identidad será una `Cuenta` con roles, y un `Creador` no es una cuenta (Gombrich nunca tendrá una). G8 queda abierta: ¿«trata sobre» es una relación del catálogo?
- **Lo que no se sabe no se inventa.** Las autorías se cargan como datos revisados a mano. Las obras de arte de Musa quedan «sin registrar»: los datos no dicen quién las pintó.
- **Tres conceptos separados.** Creador (catálogo), Vendedor (comercio, escena 17) y Cuenta (identidad).
- **Sin tocar nada existente.** La autoría es una relación nueva, no una columna en `Productos`. Las 79 pruebas anteriores siguen sin cambios y se suman 6.

## Escena 20: receptores idempotentes

Cierra R18, el riesgo alto antes de cualquier broker.

- **El problema, en vivo.** El mismo `PedidoCreado` y el mismo `PedidoEnviado`, entregados dos veces, como hace un broker "al menos una vez": sin bandeja de entrada, el stock de la acuarela baja de 18 a 14 (no a 16) y Analítica cuenta 2 pedidos.
- **Identidad (DC21, en parte).** Cada hormona trae un `EventoId` que nace solo con el evento, sin tocar ningún constructor. Un reenvío conserva el id; dos pedidos con el mismo contenido son dos hechos distintos.
- **Bandeja de entrada (DC22).** Por receptor, recuerda qué ids ya procesó; es atómica (100 entregas simultáneas procesan una). Si el receptor falla, el id se olvida para poder reintentar.
- **Dónde vive.** El bus la consulta antes de cada receptor, así que los cuatro receptores y las escenas 1–19 no cambiaron. Con un broker, cada consumidor guardaría su bandeja en la misma transacción que su efecto: en SQL, una tabla `(Receptor, EventoId)` con clave primaria.
- **La prueba fija también el problema.** `IdempotenciaTests` corre el mismo escenario sin bandeja (stock −4) y con bandeja (stock −2).

## Escena 21: pedidos en línea

Cierra R16, que bloqueaba vender con una galería real.

- **El supuesto.** `Pedidos.SucursalID` y `EmpleadoID` son NOT NULL: toda venta ocurría en un local y la registraba un empleado. Un pedido en línea a una galería no tiene ninguno de los dos.
- **La regla.** Los dos o ninguno: mostrador (los de siempre) o en línea (`Pedido.EnLinea`). En el caso de uso, una solicitud a medias es un `Resultado.Falla`; en el constructor, un error de programación que lanza, como el `CHECK` que lo prohibiría en la base.
- **Sin tocar a nadie.** `SucursalId` y `EmpleadoId` pasan a `int?`, y un `int` entra donde se espera `int?`: las escenas 1–20 y sus pruebas no cambiaron.
- **El riesgo de verdad estaba en los reportes.** Un `INNER JOIN` con `Sucursales` hace desaparecer los pedidos en línea sin dar ningún error. `ReporteVentasPorSucursal` usa la versión `LEFT JOIN` con una fila "En línea", y una prueba exige que la suma del reporte sea la suma de los pedidos.
- **En la base**, un solo despliegue: `ALTER COLUMN … NULL`, el `CHECK` de los dos o ninguno y, antes de desplegar, revisar cada `INNER JOIN` con `Sucursales` o `Empleados` en reportes y vistas.
- **Pendiente.** El envío de un pedido en línea sale desde el país del vendedor, no de una sucursal.

## Escena 22: curación como proyección

El primer contexto de la plataforma con carpeta propia: `Curacion/`.

- **La regla.** Lo que se recomienda nunca se escribe en el producto: nada de `Productos.EsBestseller` ni `EsRecomendado`, que serían una migración y un `UPDATE` masivo por cada idea de marketing.
- **Más vendidos es una proyección.** `Tendencias` escucha `PedidoEnviado` en el bus (en silencio, sin ensuciar la consola) y mantiene su propia vista. La bandeja de entrada de la escena 20 la protege de duplicados.
- **Desechable.** `Tendencias.Reconstruir` la vuelve a calcular desde los pedidos guardados; en la corrida completa, con 18 pedidos, coincide con la vista en vivo.
- **Colecciones curadas** (ejemplos): autor, fechas (una exposición tiene inicio y fin) y solo IDs. Si un producto deja de existir, la colección lo omite; el catálogo nunca supo que fue curado.
- **Lo pagado se etiqueta.** Una "galería de la semana" pagada (un Boost de Artsper) se muestra como PATROCINADA y no se mezcla con "más vendidos".
- **Vigilado.** `CuracionTests` revisa, sobre el IL, que `Curacion/` no dependa de servicios, repositorios, el bus ni la consola.

## Escena 23: negociación

"Prix négociés" de Artsper, como una célula nueva con su propia membrana.

- **Caso más simple.** Comprar a precio de lista es una negociación de cero rondas: `AgregarLinea`, como siempre.
- **Las reglas viven en la célula.** Turnos (nadie propone dos veces seguidas), no retroceder (el comprador no baja su oferta; el vendedor no sube su contraoferta), entre 0 y el precio de lista, tope de rondas (el sistema corta) y vencimiento.
- **Un piso que nunca se revela.** El vendedor tiene un mínimo; el sistema lo usa para validar contraofertas y aceptaciones, pero ningún mensaje lo dice y ningún miembro público lo expone (una prueba lo revisa por reflexión).
- **El acuerdo es para un cliente y una variante**, con 24 horas de vigencia. `Pedido.AgregarAcordado` rechaza un acuerdo ajeno, vencido o repetido, y guarda el precio como foto con `NegociacionId`. La comisión de la escena 17 sale sola sobre el precio acordado: $165 → $33 para Musa, $132 a liquidar.
- **Lo que no decide.** G9 (¿el piso es por variante o por negociación?), el uso único de un acuerdo entre pedidos (resuelto en la escena 29) y negociar piezas únicas (resuelto en la escena 31; la membrana lo rechaza por ahora).

## Escena 24: liquidaciones

Pagarle a un vendedor mueve dinero de **terceros**. Por eso aquí se juntan todas las reglas que venían escritas.

- **El sistema propone.** `Liquidacion.Proponer` toma solo los pedidos despachados y, de cada uno, solo el sub-pedido del vendedor: subtotal − comisión = neto. Del pedido #917, el bloc de Musa no aparece.
- **Una persona firma.** "sistema" o un nombre vacío no aprueban; nada se marca pagado sin aprobación.
- **Bandeja de salida (DC23).** Aprobar y encolar la orden de pago son un solo paso; el pago ocurre en una vuelta posterior. Si el proceso se cae en medio, la orden sigue ahí.
- **La trampa clásica.** La pasarela transfiere y se corta la respuesta. El reintento lleva la misma clave de idempotencia (`liquidacion-1`), la pasarela la reconoce y **no** paga dos veces.
- **Mensajes muertos (R19).** Tras 3 fallas, la orden sale de la bandeja y queda a la vista de una persona; la liquidación sigue firmada, no pagada.
- **Libro mayor de solo agregar.** Un error se corrige con un reverso y un asiento nuevo; el historial muestra los tres. En SQL: `DENY UPDATE, DELETE`.
- **Vigilado.** `LiquidacionTests` cubre todo lo anterior y revisa, sobre el IL, que el módulo no dependa de la consola ni de HTTP.

## Escena 25: estado por sub-pedido

Cierra R17. En una plataforma un pedido sale en varios paquetes: la galería despacha el lunes y Musa el viernes.

- **Caso más simple.** Con un solo vendedor, enviar su parte es enviar el pedido: un cambio de estado, una hormona, igual que antes.
- **El estado baja al sub-pedido.** `SubPedido.Estado` llegó opcional y al final. El del pedido se deriva: pasa a `Enviado` cuando salió la última parte, así que «Enviado» sigue significando «salió todo». `EstadoPedido` no ganó ningún valor nuevo.
- **Una hormona nueva, no un significado nuevo.** `SubPedidoEnviado` avisa cada parte; `PedidoEnviado` sale una vez y al final. El inventario y las escenas 1–24 no se enteran de que ahora hay partes.
- **La membrana.** Con una parte enviada, el pedido no acepta líneas ni descuentos y no se cancela entero: eso sería un reembolso parcial (G10, pendiente).
- **Lo que destraba.** La galería se liquida cuando sale **lo suyo**, sin esperar a Musa.
- **La base (expandir).** Tabla `SubPedidos (PedidoID, VendedorID, Estado, FechaEnvio, Guia)` rellenada con una fila por pedido de Musa; `Pedidos.Estado` se sigue escribiendo en la misma transacción.
- **Vigilado.** `EstadoSubPedidoTests`: primero la caracterización del envío entero (commit `test:` antes del cambio), después las reglas nuevas.

## Escena 26: umbrales con moneda

Cierra R15. «Corporativo: 10 % desde 2,000», «envío 15» y «1 punto cada 100» eran dólares sin decirlo.

- **El bug silencioso.** Un pedido corporativo de 64,000 CLP (EJEMPLO) pasaba el umbral de 2,000 y recibía 6,400 CLP de descuento: se comparaban pesos contra un número pensado en dólares. No había ningún error.
- **Un porcentaje no tiene moneda; un umbral sí.** `IReglaDescuento.Calcular(Dinero)` llega con un cuerpo por defecto, así que Regular, Premium y VIP no cambiaron. Solo Corporativo, que tiene umbral, lo redefine.
- **`Umbral`.** Un monto por moneda, que define el negocio (redondo y estable), nunca el tipo de cambio del día. Sin la moneda, falla con nombre.
- **Lo de siempre no se movió.** Los constructores públicos son los mismos (la escena 10 sigue viendo «(nada)» en Lealtad); otra moneda entra por `ConUmbral`.
- **Envío.** Los cargos fijos dicen su moneda (`TarifasEnvio`); cotizar en otra moneda falla con el motivo, porque falta la tarifa y el precio en esa moneda (G11).
- **La base (expandir).** `Umbrales (Clave, Moneda, Monto, VigenteDesde)`: una moneda nueva son filas que aprueba el negocio, no un deploy.
- **Vigilado.** `UmbralesTests`: primero la caracterización de los bordes (commit `test:` antes del cambio), después las reglas nuevas.

## Escena 27: bandeja de salida

Cierra DC23 para las hormonas (en pagos ya estaba desde la escena 24) y con eso R4.

- **El problema.** `GuardarAsync(pedido)` y luego `PublicarAsync(evento)` son dos escrituras. Con el broker caído, el pedido existe y nadie se entera: la hormona no queda en ninguna parte.
- **Juntos.** `IRepositorioPedidos.GuardarAsync` recibe las hormonas (opcional) y las guarda con el pedido en la misma «transacción». La bandeja vive en la misma base que los pedidos.
- **El relevo.** `BandejaDeSalida.DespacharAsync` publica en orden de llegada y se detiene en la primera que no sale. El servicio lo intenta enseguida; lo que no sale, sale en la próxima vuelta.
- **Al menos una vez.** Si el broker recibe y la confirmación se pierde, se republica con el mismo `EventoId` y la bandeja de entrada del receptor (escena 20) lo ignora: un solo aviso.
- **Mensajes muertos.** Tras 3 fallas la hormona sale de la fila y la ve una persona; las que siguen pasan.
- **Lo de siempre no se movió.** El constructor de `ServicioPedidos` y los 4 métodos de `IRepositorioPedidos` que enseña la escena 4 son los mismos; una prueba de caracterización lo vigila.
- **En SQL.** `INSERT Pedidos` + `INSERT BandejaDeSalida` en la misma transacción; el relevo, un `BackgroundService` con `PeriodicTimer` (o CDC).
- **Falta.** R19 del lado de los receptores: uno que falla siempre no tiene todavía quién lo reintente ni lo vea.

## Escena 28: mensajes muertos

Cierra R19 del lado de los receptores. Hasta aquí, un receptor que fallaba se escribía en consola y la hormona se perdía para él.

- **Lo pasajero.** `PoliticaDeReintentos(3, 20 ms)`: Facturación (EJEMPLO) tarda dos veces y al tercer intento lo logra, con espera creciente (20 ms, 40 ms). No queda nada pendiente.
- **Lo venenoso.** Un `PedidoCreado` del cliente 999: Notificaciones lo busca con `First()` y no está. Tras 3 intentos queda en mensajes muertos **solo para Notificaciones**; Analítica y Facturación ya lo procesaron y la hormona siguiente pasa.
- **Una persona decide.** Facturación se cae, el #944 queda muerto; vuelve, se reintenta y se procesa una vez. Reintentarlo de nuevo no hace una segunda factura: ya no está en la cola y la bandeja de entrada lo cuidaría igual.
- **Lo de siempre no se movió.** La política es un parámetro opcional al final del bus y por defecto es un intento: la escena 20 se ve igual. `Program.cs` usa 3.
- **Con un broker.** Azure Service Bus tiene una subcola de mensajes muertos por suscripción; RabbitMQ, un dead-letter exchange.
- **Pendiente.** No reintentar lo que se sabe permanente; y aquí los reintentos detienen la fila mientras esperan (en un broker, no).

## Escena 29: acuerdo de uso único

Cierra el pendiente de la escena 23: un precio negociado vale para **una** compra.

- **El límite de la célula.** El pedido rechaza el mismo acuerdo dos veces dentro de él, pero no puede saber qué hay en otro pedido: #931 y #932 lo aceptaban los dos. No es un bug de la membrana; la regla no le pertenece.
- **Tomar antes de agregar.** `ServicioAcuerdos.Usar` toma el acuerdo con `IRegistroAcuerdos` (atómico) y recién después llama a `AgregarAcordado`. Con 200 pedidos a la vez, gana uno.
- **Compensación.** Si el pedido lo rechaza (otro cliente, vencido…), el acuerdo se suelta: nunca queda tomado por nadie.
- **Cancelar (G12, provisional).** Si el pedido se cancela, el acuerdo vuelve a estar disponible mientras no venza; si se envió, no.
- **La base.** `UPDATE AcuerdosDePrecio SET PedidoID = @p WHERE NegociacionID = @n AND PedidoID IS NULL` y gana quien obtiene `@@ROWCOUNT = 1`. Un índice UNIQUE filtrado en `DetallePedidos` sería más simple, pero bloquearía la liberación al cancelar.
- **Sin tocar.** `Pedido.AgregarAcordado`, `Negociacion` y las escenas 1–28. Mismo patrón que la reserva de la escena 18.

## Escena 30: un broker de verdad

El cuarto peldaño de la escalera (DC24). Llega al final a propósito: idempotencia (20), bandeja de salida (27) y mensajes muertos (28) ya esperaban lo que trae un broker.

- **Un adaptador.** `BusRabbitMq` implementa `IBusDeEventos` con RabbitMQ.Client 7.3.1. Nada de Dominio, Aplicacion ni los receptores sabe que existe; `Program.cs` lo elige con `MUSA_BUS`.
- **La traducción.** `EventoId` → `MessageId`, tipo → `Type`, JSON persistente; exchange topic `musa.hormonas`; una cola quorum por receptor y tipo; confirmaciones del publicador.
- **Reintentos y muertos.** El adaptador cuenta los intentos (copia a la cola de ESE receptor con `musa-entrega`) y en el último rechaza sin reencolar: el broker la manda a `musa.muertos`. Primero se intentó con el conteo del broker (`x-delivery-count`) y en las pruebas no llegaba: el mensaje venenoso se reentregaba sin fin. Por eso se cuenta del lado propio.
- **El contrato.** `tests/Musa.Demo.IntegracionTests/ContratoDelBus.cs`: 5 pruebas escritas una vez, corridas contra `BusEnMemoria` (siempre) y contra RabbitMQ 4 en un contenedor (Testcontainers; se saltan sin Docker). 10/10.
- **Todo el demo.** Con `MUSA_BUS`, las 30 escenas corren sobre RabbitMQ y las hormonas de las escenas 1–29 son las mismas que en memoria.
- **Deuda escrita.** `Suscribir` es síncrono (espera la E/S al arrancar); las tuplas viajan como `Item1`/`Item2` (DC25: un contrato explícito); los receptores siguen en el mismo proceso.

## Escena 31: negociar una pieza única

Cierra el último pendiente de la escena 23. Una oferta por una obra única junta dos cosas que ya existían: la negociación (23) y la reserva atómica (18).

- **Negociar no aparta.** Mientras se negocia, la obra sigue a la venta. Apartarla al abrir la negociación regalaría 48 horas de exclusividad a cualquiera que ofrezca poco.
- **Aceptar sí, y primero se aparta.** `ServicioPiezaNegociada.AceptarYApartar` aparta la obra para el pedido del comprador por lo que dura el acuerdo (24 h), después le pide a la célula que acepte, y recién entonces agrega la línea. Si la obra ya no está, no acepta y la negociación sigue abierta; si la célula no acepta (bajo el piso, vencida), suelta la obra.
- **La membrana.** `Pedido.AgregarEjemplarAcordado` junta las reglas del ejemplar (uno concreto, cantidad 1, nunca dos veces) y las del acuerdo (cliente, variante, vigencia, moneda, sin pasar la lista, una vez).
- **Lo que no puede fallar, lanza.** Con la obra apartada y el acuerdo recién nacido, tomar el acuerdo y agregar la línea no pueden fallar por una regla: si fallan, es un error de programación.
- **La carrera.** 100 compradores a precio de lista contra la aceptación: un solo dueño, y la negociación queda aceptada solo si ganó la obra.
- **Vencen juntos.** Si no paga en 24 horas, la reserva y el acuerdo vencen a la vez y la obra vuelve a la venta.
- **G13 (provisional).** ¿Aceptar aparta la obra, y por cuánto? Hoy: sí, 24 h.

## Escena 32: un receptor en otro proceso

El siguiente peldaño después del broker: una célula se muda de proceso sin cambiar lo que hace.

- **La misma clase.** `src/Musa.Notificaciones` es un Generic Host de .NET con un solo `BackgroundService` (`ReceptorRemoto`) que suscribe la célula `Notificaciones` de siempre a RabbitMQ.
- **La misma cola.** Usa el mismo nombre de receptor que el demo, así que la cola es `musa.Notificaciones.PedidoCreado`. Con `MUSA_RECEPTORES_REMOTOS=Notificaciones`, el demo deja de suscribirla.
- **Probado con dos procesos de verdad.** `ProcesoRemotoTests` lanza `dotnet Musa.Notificaciones.dll` contra RabbitMQ en un contenedor y publica el mismo evento dos veces: el otro proceso avisa una vez e ignora el duplicado. A mano: con el worker apagado, el aviso espera en la cola y llega cuando vuelve.
- **El relevo, solo.** `RelevoBandejaDeSalida` despacha lo pendiente cada 5 s con un `PeriodicTimer` cuando hay broker; ya no depende de que alguien cree un pedido.
- **Lo que deja de ser cierto.** La bandeja de entrada vive en la memoria de cada proceso: con dos instancias de Notificaciones, un duplicado que llegue a la otra no se detecta. Para escalar, va a una tabla compartida. Y Notificaciones referencia el proyecto entero del demo: lo que debería compartir son los contratos de las hormonas (DC25).

## Escena 33: el contrato de las hormonas

Cierra DC25. Mientras todo vivía en un proceso, el contrato era el tipo de C#; en el cable eso deja de alcanzar.

- **v0, grabado.** Los cuerpos que publicaba la escena 30, generados con ese mismo serializador (`Salida/Contratos/hormona-*.v0.json`): tuplas como `Item1`/`Item2` y `TotalConMoneda`, una propiedad calculada que viajaba de regalo.
- **v1, escrito a mano.** `ContratoHormonas` escribe campo por campo, en camelCase, con nombres explícitos (`productoId`, `cantidad`). El sobre lleva `Type = musa.pedido.creado` y `musa-version = 1`; la routing key no cambia, para no tocar las colas existentes.
- **Lector tolerante.** Entiende v0 y v1, ignora campos que no conoce y deja en null lo opcional que falte. Lo obligatorio que falte, o con un tipo equivocado, es un sobre ilegible: va a muertos sin gastar reintentos.
- **Referencia.** El escritor tiene que producir `hormona-*.v1.json` byte a byte: cambiar el contrato obliga a regrabar, y eso se ve en el diff.
- **El día del despliegue.** `MensajesViejosTests` publica un cuerpo v0 en RabbitMQ real, como el publicador anterior, y el consumidor nuevo lo entiende.
- **Documentado.** `docs/asyncapi.yaml` (AsyncAPI 3.0): canales, mensajes, campos obligatorios y las reglas de evolución.

## Escena 34: fallas permanentes

Cierra el pendiente de la escena 28: reintentar sirve para lo pasajero, no para lo que nunca va a funcionar.

- **El receptor dice qué pasó.** Notificaciones ya no usa `First()` (que fallaba con un mensaje del runtime en inglés): si el cliente no existe, lanza `FallaPermanente("el cliente 999 no existe")`.
- **La política decide.** `PoliticaDeReintentos` recibe, opcional y al final, `EsPermanente`. Con `FallaDeclaradaPermanente` (lo que usan `Program.cs` y `Musa.Notificaciones`), una falla permanente va directo a mensajes muertos en el primer intento; un timeout se sigue reintentando. Sin criterio, todo se reintenta como en la escena 28.
- **En los dos transportes.** `BusEnMemoria` y `BusRabbitMq` preguntan lo mismo (`Reintenta(ex, intento)`), y el contrato del bus suma una prueba que pasa contra los dos.
- **Lo visible en escenas anteriores.** La escena 28 ahora muestra «el cliente 999 no existe» en vez del mensaje del runtime, con los mismos 3 intentos (su política no tiene criterio).

## Escena 35: la bandeja de entrada compartida

Cierra lo que dejó escrito la escena 32: para correr varias instancias de un receptor, la memoria de «qué ya procesé» no puede vivir en cada una.

- **El problema, fijado.** Dos instancias con su propia bandeja procesan el mismo duplicado dos veces; con la misma bandeja, una.
- **La tabla.** `BandejaDeEntradaSql` implementa `IBandejaDeEntrada` con `PRIMARY KEY (Receptor, EventoId)`. `PrimeraVez` es un `INSERT`: si choca con la clave (2627), es un duplicado. Los dos buses reciben la interfaz; la de memoria sigue siendo el caso más simple.
- **Probado de verdad.** Un SQL Server **de prueba** en su propio contenedor (Testcontainers), con una base nueva por prueba, nunca la de Musa. 50 instancias a la vez → 1 gana. Dos procesos `Musa.Notificaciones` compiten por la cola y comparten la tabla → copias del mismo evento repartidas entre los dos, un solo aviso.
- **En vivo.** `MUSA_BANDEJA` (cadena de conexión) en `Musa.Notificaciones`, en dos terminales.
- **Lo que no resuelve.** Un email no vive en la base: si el proceso muere entre el `INSERT` y el envío, queda como procesado sin aviso. Un efecto que sí vive en la base va en la misma transacción.
- **La primera escritura del demo.** Va a su propia tabla, con su propia conexión, idealmente en una base de mensajería: nunca toca las 9 tablas de Musa.

## Escena 36: Notificaciones depende solo del contrato

Cierra lo que dejó escrito la escena 32: separados en procesos, pero no en despliegues, porque Notificaciones referenciaba el demo entero para reusar una clase.

- **`Musa.Contratos`.** Las hormonas, `Dinero` y `ContratoHormonas`, con las grabaciones v0/v1. No depende de ningún proyecto de Musa. `Dinero` vive aquí a propósito: es vocabulario compartido (shared kernel).
- **`Musa.Plataforma`.** Infraestructura sin reglas de negocio: los dos buses, la política de reintentos, `FallaPermanente`, las bandejas de entrada y `Ui`. Solo conoce el contrato.
- **Notificaciones, con lo suyo.** `Destinatario` (su modelo del cliente: id y nombre), `DirectorioEnMemoria` (su copia de los datos de referencia) y `AvisosDePedido` (su receptor, mismo texto y misma `FallaPermanente`). Referencia solo el contrato y la plataforma.
- **Dos receptores, escrito.** El demo conserva su Notificaciones en proceso; cuando el servicio sea el único que avisa, el demo borra el suyo (estrangulamiento).
- **Vigilado.** `DependenciasEntreProcesosTests` lee las referencias de los ensamblados compilados: si alguien vuelve a referenciar el demo desde Notificaciones, se pone rojo. `NucleoLimpioTests` prohíbe ahora `Musa.Plataforma` y RabbitMQ en el dominio.
- **Movido con `git mv`.** La lógica de cada clase es la misma; las pruebas de procesos (escenas 32 y 35) pasan con el Notificaciones nuevo y la salida de las escenas 1–35 no cambió.

## Escena 37: una fila por receptor

Cierra el último pendiente de R19: con una sola fila, un receptor que espera su reintento detenía a todos (head-of-line blocking).

- **La fila central solo reparte.** Cada receptor tiene su propio `Channel` y lo atiende en orden, de a una. Su lentitud y sus reintentos se quedan en su fila.
- **El orden que se garantiza.** Por receptor, también entre tipos distintos (una fila por receptor, no por tipo). Entre receptores distintos nunca estuvo garantizado: en la salida del demo, las mismas líneas pueden aparecer en otro orden entre receptores.
- **Probado.** Caracterización primero (el orden por receptor, también con un reintento). Después: Analítica termina sus 10 hormonas en menos de 1 s mientras Facturación espera 2 s para reintentar. Corrida contra el bus anterior, esa prueba falla (Analítica esperó 2014 ms).
- **`EsperarInactivo`.** Sigue significando «todos los receptores terminaron todo»: cuenta entregas, no hormonas.
- **Como un broker.** RabbitMQ ya tenía una cola por receptor (escena 30); el bus en memoria ahora se le parece más.

## Escena 38: los puertos, del lado de quien los usa

Cierra R2, aceptado desde el principio: las interfaces vivían en `Datos/`, junto a sus implementaciones.

- **Lo que ya estaba bien.** La caracterización confirmó que Aplicación, Mensajería, Curación y Liquidaciones solo usaban interfaces de `Datos/`, nunca una clase concreta.
- **Lo que estaba mal.** La flecha: para pedir «dame los clientes», el núcleo tenía `using Musa.Demo.Datos`, la carpeta de quien los guarda.
- **Ahora.** Las 9 interfaces viven en `Puertos/` (namespace propio); `Datos/` solo las implementa. Los consumidores no referencian `Datos/`; la raíz de composición y las escenas sí, porque eligen implementaciones.
- **Vigilado.** `PuertosTests` lee el IL: los consumidores no referencian `Datos/`, `Datos/` no declara interfaces, cada puerto tiene implementación y los puertos no conocen `Datos/` ni `Salida/`.
- **Solo forma.** `git mv` del archivo de interfaces y extracción de las otras seis con sus comentarios; fuera de eso, solo cambiaron líneas `using` (verificado en el diff).

## Escena 39: el envío por capacidades

Cierra R6: dos reglas de envío decidían con ids de categoría escritos en el código (`[1, 2, 5]` y `[1, 2, 3]`).

- **La regla pregunta por la capacidad.** `EmbalajeFragil` usa `c.Tiene(Capacidad.Fragil)`; `CertificadoAutenticidad`, `c.Tiene(Capacidad.Original)`.
- **El dato dice quién la tiene.** `CapacidadesPorCategoria.DeHoy` tiene los mismos datos de siempre, en un solo lugar y con nombre. El cotizador los agrega al contexto (parámetro opcional, inyectable); mañana se cargan de una tabla `CategoriaCapacidades`.
- **Lo de siempre no se movió.** `CapacidadesTests` caracterizó qué cargos aplican a cada una de las 8 categorías antes del cambio; ninguna cambió.
- **La prueba de que ya no mira ids.** Con el dato vacío, la Pintura no paga embalaje; con una categoría inventada (EJEMPLO: 99 Vitrales) marcada frágil, paga embalaje sin tocar ninguna regla.

## Escena 40: un broker gestionado (Azure Service Bus)

El paso de la escalera DC24 después de RabbitMQ: no operar el broker. Rama independiente: sale de la escena 39.

- **El adaptador.** `BusServiceBus` (`src/Musa.Plataforma.ServiceBus`, SDK oficial `Azure.Messaging.ServiceBus` 7.21.0): un tópico `musa.hormonas` y una suscripción por receptor y tipo, filtrada por `Subject`. El cuerpo es el contrato v1 de siempre.
- **Lo que el servicio trae de serie.** Cuenta las entregas (`DeliveryCount`) y tiene una subcola de muertos por suscripción: el adaptador no lleva su propio contador como en RabbitMQ. Lo permanente va directo a muertos.
- **Probado con el emulador oficial.** `mcr.microsoft.com/azure-messaging/servicebus-emulator` y su SQL Server, en una red propia (Testcontainers). El mismo `ContratoDelBus` pasa 6 de 6, y todo el demo con `MUSA_SERVICEBUS` produce las mismas hormonas que en memoria.
- **Contra Azure real (lo corres tú).** Un namespace nivel Standard (Basic no tiene tópicos) y:

  ```bash
  dotnet user-secrets set MUSA_SERVICEBUS "<cadena del namespace>" --project src/Musa.Demo
  dotnet run --project src/Musa.Demo -- --todas
  ```

  La cadena queda en `~/.microsoft/usersecrets/musa-demo`, fuera del repositorio; una variable de entorno con el mismo nombre la reemplaza.
- **El emulador en vivo.** Dos contenedores en una red: SQL Server (`ACCEPT_EULA=Y`, `MSSQL_SA_PASSWORD`) y el emulador (`SQL_SERVER=<alias del SQL>`, el mismo `MSSQL_SA_PASSWORD`, `Config.json` con el namespace `sbemulatorns`, puertos 5672 y 5300). Cadenas: `Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;` y, para administrar, la misma con `localhost:5300` en `MUSA_SERVICEBUS_ADMIN` (es la clave pública de desarrollo que documenta Microsoft, no un secreto).
- **Límites del emulador.** No persiste entre reinicios, 10 conexiones, 50 entidades; en un Mac arm64 corre emulado (imagen amd64).

## Escena 41: Amazon SQS

Otra nube, el mismo contrato. Se construyó en paralelo con la escena 40: las dos salen de la 39.

- **SQS es una cola, no un bus.** El abanico lo da SNS: un tópico `musa-hormonas` y una cola por receptor y tipo, suscrita con un filtro por tipo y entrega cruda. ElasticMQ no emula SNS: en ese modo el publicador lista las colas `musa-*-Tipo` y deja una copia en cada una. Es una diferencia real con AWS, escrita.
- **Reintentos y muertos.** SQS cuenta las recepciones (`ApproximateReceiveCount`); esperar es cambiar la visibilidad (en segundos). Al rendirse, o con una falla permanente, se copia a `…-muertos` y luego se borra: si el proceso cae en medio queda duplicado, nunca perdido.
- **Orden.** Colas estándar: «lo mejor posible». Para orden estricto por receptor, colas FIFO (otro paso).
- **Probado con ElasticMQ, sin cuenta.** El mismo `ContratoDelBus` pasa 6 de 6, y todo el demo con `MUSA_SQS=http://localhost:9324` produce las mismas 89 hormonas que en memoria:

  ```bash
  docker run -d --rm --name musa-elasticmq -p 9324:9324 softwaremill/elasticmq-native
  MUSA_SQS=http://localhost:9324 dotnet run --project src/Musa.Demo -- --todas
  ```

- **LocalStack y AWS real.** En sus propias ramas (`features/BrokerSqsLocalStack`, `features/BrokerSqsAws`): el mismo adaptador con SNS; las credenciales son tuyas y nunca pasan por el código.

### SQS en LocalStack (con tu cuenta)

LocalStack emula SNS + SQS como en AWS, pero hoy exige un token de cuenta para arrancar. El token es tuyo: se exporta en tu terminal y nunca se escribe en el repositorio.

```bash
export LOCALSTACK_AUTH_TOKEN=…   # el de tu cuenta de LocalStack
dotnet test tests/Musa.Demo.IntegracionTests --filter ContratoSqsLocalStack   # el mismo contrato, con SNS
docker run -d --rm --name musa-localstack -p 4566:4566 -e LOCALSTACK_AUTH_TOKEN -e SERVICES=sqs,sns localstack/localstack
MUSA_SQS=http://localhost:4566 MUSA_SNS=http://localhost:4566 dotnet run --project src/Musa.Demo -- --todas
```

Sin el token, `ContratoSqsLocalStack` se salta (y no descarga la imagen). Este paso no se corrió al escribirlo: no había token.

### SQS en AWS real (con tu cuenta)

El mismo adaptador, con SNS. Las credenciales salen de la cadena estándar de AWS (tu perfil en `~/.aws` o variables `AWS_*`): nunca van en el repositorio. AWS puede cobrar, así que las pruebas corren solo si las habilitas a propósito, y cada una borra al terminar todo lo que creó (suscripciones, tópico, colas y colas de muertos).

```bash
aws configure --profile musa        # o: aws sso login --profile musa
export AWS_PROFILE=musa AWS_REGION=us-east-1
MUSA_PRUEBAS_AWS=1 dotnet test tests/Musa.Demo.IntegracionTests --filter ContratoSqsAws
MUSA_SQS=aws dotnet run --project src/Musa.Demo -- --todas   # crea musa-hormonas y sus colas: bórralas después
```

Sin `MUSA_PRUEBAS_AWS=1` o sin credenciales, `ContratoSqsAws` se salta. Este paso no se corrió al escribirlo: no había cuenta de AWS. Lo que sí se probó: `BorrarRecursosAsync` no deja ninguna cola del bus (contra ElasticMQ), y liberar el bus dos veces ya no falla (la prueba de limpieza lo descubrió).

## Escena 42: observabilidad

Cierra R20: un hecho sin hora no se puede ordenar, y un pedido que cruza bandejas, brokers y procesos no se puede seguir con un log por pieza.

- **La hora del hecho.** Cada hormona trae `OcurrioEn` (nace sola, como `EventoId`); en el cable, `ocurrioEn`, opcional y compatible. La prueba de referencia del contrato se puso roja, como debía: se regrabó a propósito (`hormona-*.v1-con-hora.json`) y las v1 anteriores siguen grabadas y entendidas.
- **Trazas sin paquetes nuevos.** `System.Diagnostics.Activity`, la base de OpenTelemetry: un tramo por paso (crear pedido, despachar, publicar, cada receptor) con nombres `messaging.*`. El contexto W3C (`traceparent`) viaja en los encabezados: AMQP en RabbitMQ, `ApplicationProperties` en Service Bus.
- **Lo difícil: la bandeja de salida.** El contexto se guarda con cada hormona; el relevo publica después, en otra tarea y sin traza ambiente, y todo sigue colgando del mismo «crear pedido». La traza muestra también el despacho que falló con el broker caído.
- **Reintentos y muertos.** Cada intento fallido es un evento del tramo del receptor; un mensaje muerto guarda su `traceparent` para encontrarle el origen.
- **Probado entre procesos.** `TrazasEntreProcesosTests`: el receptor es hijo del que publicó en RabbitMQ y en el emulador de Service Bus, y `Musa.Notificaciones`, en otro proceso, imprime la misma traza que abrió la prueba.
- **Sin oyente, sin costo.** Sin un `ActivityListener` o un exportador, .NET no crea los tramos: la salida de las escenas 1–41 no cambió.
- **Pendiente.** SQS (en su rama) aún no propaga el `traceparent`, y falta un exportador de OpenTelemetry hacia un colector (Jaeger o el panel de Aspire) para mirar las trazas fuera de la consola.
