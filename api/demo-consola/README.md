# Musa · demo en consola de código mantenible y evolutivo

Demo para mostrarle a un cliente cómo una tienda online de arte puede crecer sin reescribirse.
Usa las **9 tablas de Musa** y recorre **11 conceptos**, uno por escena.

```bash
dotnet run --project src/Musa.Demo              # menú interactivo
dotnet run --project src/Musa.Demo -- --todas   # las 11 escenas seguidas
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

## Cómo se relacionan las 9 tablas con el código

| Tabla | En el código |
|---|---|
| Paises, Sucursales, Empleados, TiposCliente, Clientes, Categorias, Productos | `record` inmutables, leídos con `ILectorCatalogo` |
| Pedidos + DetallePedidos | `Pedido` (la célula) + `DetallePedido`. Viven solo en memoria y siguen desde el #101 |

Como en el ejercicio 39, `DetallePedido.PrecioUnitario` guarda el precio **del momento de la venta**, no el `Productos.Precio` actual.
