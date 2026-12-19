# Mapa mental: de lo más abstracto a lo más concreto

Una sola pregunta atraviesa las 41 escenas del demo: **¿puede este código crecer sin reescribirse y sin desatar el caos?**

> Las escenas 40 (Azure Service Bus) y 41 (Amazon SQS) son caminos independientes desde la escena 39, en ramas separadas: el mapa las muestra juntas porque responden la misma pregunta con dos nubes distintas.
El mapa la baja en seis niveles. Cada nivel se apoya en el anterior: primero una forma de pensar, después los principios,
después el ritual para cambiar, y recién entonces los cambios concretos de negocio, de comunicación y de código.

**Versión visual e interactiva:** [Mapa mental de Musa](https://claude.ai/artifact/PyBm1djdGxRgKkn7Q6T7N8). Los mismos seis niveles como aumentos de un microscopio (×1 → ×100 000); cada nodo muestra su idea, sus escenas, dónde vive en el código y qué prueba lo vigila, y un buscador marca el camino de cualquier escena. Es privada: hay que compartirla desde su menú para que otros la abran.

Para aprender rápido sin perder contexto, léelo de arriba hacia abajo. Para preparar una entrevista, al revés: toma una escena
y súbela hasta su idea (la columna «Idea» de cada tabla es la respuesta corta).

```mermaid
mindmap
  root((Código que crece sin caos))
    N1 Forma de pensar
      Células y membranas
      Hormonas entre células
      El caso más simple
      La foto del momento
      Lo único lo decide la base
      Nada se pierde en silencio
      Se comparte el contrato
    N2 Principios
      OOP y SOLID
      Interfaz o abstracta
      Inyección de dependencias
      Asíncrono y paralelo
      Eventos y Rx
      Acoplamiento y cohesión
      Composición
      Resultado o excepción
    N3 Ritual para cambiar
      Caracterizar antes
      Expandir y contraer
      Opcional y al final
      Lector tolerante
      Funciones de aptitud
      Decisiones y riesgos escritos
    N4 El negocio evoluciona
      Catálogo
        Variante
        Ejemplar
        Creador
        Capacidades
      Dinero
        Moneda
        Umbrales
      Plataforma
        Vendedor uno
        Pedido en línea
        Sub-pedido
        Liquidaciones
      Comercial
        Negociación
        Acuerdo único
        Pieza única
      Curación
      Organización
        Subdivisión
        Organigrama
    N5 La comunicación se distribuye
      Entes externos
      Idempotencia
      Bandeja de salida
      Mensajes muertos
      Fallas permanentes
      Fila por receptor
      Contrato explícito
      Broker RabbitMQ
      Proceso aparte
      Bandeja compartida
      Solo el contrato
      Puertos
      Observabilidad
      Broker gestionado
        Azure Service Bus
        Amazon SQS
    N6 Lo concreto
      Proyectos
      Las 9 tablas
      Pruebas
      Comandos
```

## N1 · Forma de pensar (las metáforas que ordenan todo lo demás)

| Idea | Qué significa en una frase | Dónde se ve primero |
|---|---|---|
| **Células y membranas** | Un objeto protege su estado y solo cambia por mensajes; la membrana dice sí o no | Escena 1, `Pedido` |
| **Hormonas** | Las células no se llaman: publican hechos y quien quiera escucha | Escena 8, el bus |
| **El caso más simple** | Cada generalización hace que lo de hoy sea su caso trivial: nada de lo anterior cambia de significado | Escenas 14, 17, 26 |
| **La foto** | Lo que importa del momento de la venta se copia (precio, dirección, moneda); no se recalcula | Escenas 12, 16 |
| **Lo único lo decide una operación atómica** | Una obra única, un acuerdo, un evento procesado: gana quien obtiene la fila, no quien preguntó primero | Escenas 18, 29, 35 |
| **Nada se pierde en silencio** | Lo que falla queda a la vista de una persona: muertos, bandeja de salida, reportes que suman | Escenas 21, 27, 28 |
| **Se comparte el contrato, no el código** | Entre procesos viaja la forma del mensaje; cada uno tiene su propio cuerpo | Escenas 33, 36 |

## N2 · Principios de diseño (escenas 1–11)

| Escena | Principio | Idea corta |
|---|---|---|
| 1 | Alan Kay | El estado vive detrás de la membrana; se le habla con mensajes |
| 2 | OOP | El descuento por tipo de cliente, sin `if`/`switch` |
| 3 | Interfaz o clase abstracta | Capacidad sin estado vs. esqueleto con código compartido |
| 4 | SOLID | VIP se agrega sin tocar nada; una promoción mal hecha viola Liskov |
| 5 | Inyección de dependencias | Singleton, Scoped y Transient, vistos con sus ids |
| 6–7 | Asíncrono y paralelo | Esperar E/S sin bloquear no es lo mismo que repartir CPU |
| 8–9 | Eventos y Rx | Quien publica no sabe quién escucha; los flujos se componen |
| 10 | Acoplamiento y cohesión | Lealtad llega con una línea |
| 11 | Composición | El envío se arma con piezas que deciden si aplican |
| — | `Resultado` o excepción | Regla de negocio → `Resultado`; error de programación → se lanza |

## N3 · El ritual para cambiar sin romper

1. **Caracterizar antes.** Un commit `test:` fija lo que ya funciona; el `feat:` o `refactor:` viene después y esas pruebas no se tocan.
2. **Expandir y contraer.** Primero se agrega lo nuevo junto a lo viejo; se quita lo viejo cuando nadie lo usa.
3. **Opcional y al final.** Campos y parámetros nuevos llegan opcionales y al final: nadie que ya llamaba tiene que cambiar.
4. **Lector tolerante.** Se ignora lo desconocido y lo opcional que falta queda vacío; renombrar es crear algo nuevo.
5. **Funciones de aptitud.** Pruebas que vigilan propiedades (núcleo limpio, puertos, dependencias entre procesos), no solo resultados.
6. **Escribir las decisiones.** `ARCHITECTURE.md`: decisiones (DC), riesgos (R) y preguntas al cliente (G), con lo que se descartó y cuándo revisarlo.

## N4 · El negocio evoluciona (de tienda a plataforma)

| Rama | Escenas | Idea |
|---|---|---|
| **Catálogo** | 14 Variante · 18 Ejemplar · 19 Creador · 39 Capacidades | El producto es la idea, la variante lo que se vende, el ejemplar la pieza única; las reglas preguntan por capacidades, no por ids |
| **Dinero** | 16 Moneda · 26 Umbrales | Un monto sin moneda es media verdad; un porcentaje no tiene moneda, un umbral sí |
| **Plataforma** | 17 Vendedor #1 · 21 En línea · 25 Sub-pedido · 24 Liquidaciones | Musa es el primer vendedor; cada vendedor despacha y cobra lo suyo; pagar a terceros exige firma y no pagar dos veces |
| **Comercial** | 23 Negociación · 29 Acuerdo único · 31 Pieza única | Una célula nueva; lo que una célula no ve (otros pedidos, otra obra) lo decide una operación atómica |
| **Curación** | 22 | Una proyección que se tira y se reconstruye |
| **Organización** | 12 Subdivisión · 13 Organigrama | Un requerimiento nuevo entra por el glosario y una foto; la recursividad tiene ciclos que rechazar |

## N5 · La comunicación se distribuye (sin desatar el caos)

El orden importa: primero lo que hace tolerable a un broker, después el broker.

| Paso | Escenas | Idea |
|---|---|---|
| Hablar con un ente externo | 15 | Adaptador y capa anticorrupción; contratos grabados; su caída es un `Resultado` |
| Recibir dos veces sin dos efectos | 20 · 35 | `EventoId` y bandeja de entrada; para varias instancias, una tabla con clave primaria |
| No perder lo que se publica | 27 | Bandeja de salida: el hecho y su hormona se guardan juntos |
| No perder lo que falla | 28 · 34 | Reintentos y mensajes muertos; lo permanente va directo |
| No detener a los demás | 37 | Una fila por receptor |
| Que lo que viaja sea un documento | 33 | Contrato v1 explícito, versiones viejas grabadas, AsyncAPI |
| Un broker de verdad | 30 · 40 · 41 | RabbitMQ, Azure Service Bus y Amazon SQS detrás de la misma interfaz, el mismo contrato de pruebas |
| Seguir un pedido de punta a punta | 42 | Una traza W3C desde «crear pedido» hasta cada receptor, aunque pase por la bandeja de salida, un broker y otro proceso |
| Elegir nube sin reescribir | 40 · 41 | Service Bus trae tópicos, conteo de entregas y muertos de serie; SQS es una cola y el abanico lo da SNS (sin SNS, por nombre de cola) |
| Separar procesos y despliegues | 32 · 36 · 38 | La célula se muda; comparte solo el contrato; los puertos viven con quien los usa |

## N6 · Lo concreto

- **Proyectos.** `Musa.Contratos` (lo que se comparte) → `Musa.Plataforma` (transporte sin dominio) → `Musa.Plataforma.ServiceBus` y `Musa.Plataforma.Sqs` (un adaptador por nube, cada uno en su proyecto) · `Musa.Demo` (el monolito modular y sus escenas) · `Musa.Notificaciones` (un proceso aparte).
- **Las 9 tablas de Musa.** Paises, Sucursales, Empleados, TiposCliente, Clientes, Categorias, Productos, Pedidos, DetallePedidos: se leen, nunca se escriben. Las tablas nuevas (Variantes, Ejemplares, SubPedidos, Umbrales, BandejaDeEntrada…) están propuestas como pasos de expandir y contraer.
- **Pruebas.** `tests/Musa.Demo.Tests` (unitarias y de arquitectura, sin Docker) y `tests/Musa.Demo.IntegracionTests` (RabbitMQ, SQL Server y el emulador de Service Bus en contenedores; procesos aparte de verdad).
- **Comandos.** `dotnet run --project src/Musa.Demo -- --todas` · `dotnet test MusaDemo.slnx` · `MUSA_BUS`, `MUSA_SERVICEBUS`, `MUSA_SQS` (y `MUSA_SNS`), `MUSA_BANDEJA`, `MUSA_RECEPTORES_REMOTOS` para cambiar el transporte sin tocar el código.

## Un camino de estudio de 6 pasos

1. Lee la tabla N1 y explica cada metáfora con tus palabras.
2. Corre las escenas 1–11 y, en cada una, nombra el principio antes de leer la idea.
3. Abre un commit `test:` y el `feat:` que lo sigue (por ejemplo, el de la escena 25): mira qué no se tocó.
4. Elige una rama de N4 y sigue sus escenas en orden; anota qué pregunta al cliente (G) dejó abierta cada una.
5. Recorre N5 en el orden de la tabla: cada paso responde un «¿y si…?» del anterior.
6. Termina en N6: cambia `MUSA_BUS`, `MUSA_SERVICEBUS` o `MUSA_SQS` y confirma que el mismo demo corre sobre otro transporte.
