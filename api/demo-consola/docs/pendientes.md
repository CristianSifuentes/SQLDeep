# Pendientes

Lo que falta después de integrar las escenas 1–42 en `develop`, ordenado de lo más abstracto a lo más concreto.
Cada punto dice por qué importa y qué lo destraba. Las preguntas al cliente (G) están en [`evolucion.md`](evolucion.md)
y en el documento compartido «Musa: preguntas abiertas para el cliente».

## 1. Lo que decide el negocio (no se resuelve con código)

| Tema | Lo que asume hoy el código | Qué lo destraba |
|---|---|---|
| G6 · ¿En qué moneda están los precios? | USD (`Dinero.MonedaBase`) | Respuesta del cliente |
| G7 · ¿Quién absorbe el descuento: Musa o la galería? | Musa; la comisión se calcula antes del descuento | Respuesta del cliente |
| G9–G13 · Piso de negociación, cancelar una parte, umbrales por moneda, recuperar el precio acordado, apartar al aceptar | Supuestos provisionales escritos en cada escena | Reunión con el cliente |
| R9 · El óleo «original» con stock 399 | No se corrige con un `if` | Que el cliente aclare el dato |
| G1–G5 · La red social para artistas | Solo propuesta (DC11–DC13) | Decidir qué es Musa: tienda, plataforma o comunidad |

## 2. Lo que la distribución dejó a medias

- **SQS no propaga el `traceparent`.** RabbitMQ y Service Bus sí (escena 42). Falta escribirlo y leerlo en los atributos de mensaje de SQS.
- **No hay exportador de trazas.** Las trazas existen (`System.Diagnostics.Activity`), pero solo se ven en la consola. Falta OpenTelemetry con exportador OTLP hacia un colector (Jaeger o el panel de Aspire). Requiere descargar paquetes.
- **Un solo efecto, demostrado.** La bandeja de entrada y el efecto en la misma transacción SQL (por ejemplo, bajar el stock) está escrito (DC39) pero no implementado.
- **Dos receptores avisan.** El Notificaciones del demo (en proceso) y el de `Musa.Notificaciones` (otro proceso). Falta decidir cuándo se estrangula el del demo.
- **Orden estricto en SQS.** Las colas estándar no garantizan orden; para orden por receptor, colas FIFO.

## 3. Riesgos que siguen abiertos (ver `ARCHITECTURE.md`)

| Riesgo | Por qué importa | Respuesta propuesta |
|---|---|---|
| R5 · `ServicioPedidos` lee todos los clientes y variantes | Crece con el catálogo | Lecturas por id |
| R10 · Notificaciones avisa por todos los canales en cada evento | Spam cuando crezca el volumen | Preferencias del cliente y resúmenes |
| R13 · Límite de uso o caída prolongada de un proveedor | Un ente externo puede caerse horas | Caché con vencimiento y circuit breaker |
| R14 · Datos personales enviados a terceros | Notificaciones tiene su propia copia de nombres | Datos mínimos; nunca a APIs de práctica |
| R21 · Filas sin contrapresión | Un receptor lento acumula memoria | Canales acotados o el broker |

## 4. Lo que existe pero solo puede correr el dueño de las cuentas

| Qué | Cómo correrlo |
|---|---|
| Azure Service Bus real | `dotnet user-secrets set MUSA_SERVICEBUS "<cadena>" --project src/Musa.Demo` y `--todas` |
| LocalStack (SNS + SQS) | `export LOCALSTACK_AUTH_TOKEN=…` y `dotnet test --filter ContratoSqsLocalStack` |
| AWS real (SNS + SQS) | Perfil de AWS, `MUSA_PRUEBAS_AWS=1 AWS_REGION=…` y `dotnet test --filter ContratoSqsAws` (puede costar) |

## 5. Para mostrarle al negocio (el punto sellado)

1. Correr la suite completa sobre `develop` (`dotnet test MusaDemo.slnx`) y el demo (`--todas`).
2. Etiquetar esa versión (`v1.0`) con notas de versión y pasar `develop` a `main`, con confirmación del dueño.
3. Un guion de demo de 10 minutos: la célula (escena 1), una evolución sin reescribir (14 o 25), un pedido que no se pierde aunque el broker caiga (27–28) y su traza de punta a punta (42).
