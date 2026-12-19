# Musa · demo en consola de código mantenible y evolutivo

Demo para mostrarle a un cliente cómo una tienda online de arte puede crecer sin reescribirse.
Usa las **9 tablas de Musa** y recorre **11 conceptos**, uno por escena, más una escena 12 que muestra cómo entra un requerimiento nuevo.

```bash
dotnet run --project src/Musa.Demo              # menú interactivo
dotnet run --project src/Musa.Demo -- --todas   # las 12 escenas seguidas
dotnet run --project src/Musa.Demo -- --escena 8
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

## Cómo se relacionan las 9 tablas con el código

| Tabla | En el código |
|---|---|
| Paises, Sucursales, Empleados, TiposCliente, Clientes, Categorias, Productos | `record` inmutables, leídos con `ILectorCatalogo` |
| Pedidos + DetallePedidos | `Pedido` (la célula) + `DetallePedido`. Viven solo en memoria y siguen desde el #201 (Musa ya tiene 200) |

Como en el ejercicio 39, `DetallePedido.PrecioUnitario` guarda el precio **del momento de la venta**, no el `Productos.Precio` actual.

## Escena 12: cómo entró el requerimiento "ventas por estado"

Primero se aplicaron las estaciones de Intención, Descubrimiento y Auditoría del Plan estratégico FDE v2:

- **Glosario.** Ni Chile ni Ecuador tienen estados. Chile se divide en regiones y Ecuador en provincias, así que en el código el concepto se llama `Subdivision` (ISO 3166-2).
- **Definición.** ¿La venta cuenta por sucursal, por cliente o por dirección de envío? Las dos sucursales de Chile están en Santiago: por sucursal saldría **una sola región**.
- **Datos.** `Ciudad` es texto libre y "Santiago" existe en Chile y en Panamá, por eso el mapeo usa **(país, ciudad)**. El histórico se aproxima con la ciudad actual del cliente y se marca como aproximado.
- **Foto.** `Pedido.SubdivisionEnvioId` se guarda al crear el pedido, igual que `PrecioUnitario`. Si el cliente se muda, la venta no se mueve.
- **"Solo Ecuador y Chile" es dato.** Un país sin subdivisiones cargadas cae en `AgruparPorPais`. Para sumar Perú se cargan filas; no hay deploy.

La geografía vive en memoria (`GeografiaEnMemoria`) porque la base Musa no tiene tabla `Subdivisiones` y el demo nunca escribe en ella.
