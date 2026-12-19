# Musa · demo en consola de código mantenible y evolutivo

Demo para mostrarle a un cliente cómo una tienda online de arte puede crecer sin reescribirse.
Usa las **9 tablas de Musa** y recorre **11 conceptos**, uno por escena. La escena 12 muestra cómo entra un requerimiento nuevo y la 13 recorre un organigrama con recursividad.

```bash
dotnet run --project src/Musa.Demo              # menú interactivo
dotnet run --project src/Musa.Demo -- --todas   # las 13 escenas seguidas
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
| 13 | **Organigrama y recursividad** | `Empleados.JefeID` propuesto: dibujar el árbol, descendientes, ruta hacia arriba con un `while`, ventas por rama y rechazo de ciclos | `Dominio/Organigrama.cs` |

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

## Escena 13: organigrama y recursividad

- **El dato que falta.** Musa no tiene jerarquías: ninguna tabla tiene una FK hacia sí misma. La propuesta es `Empleados.JefeID → Empleados.EmpleadoID`, una lista de adyacencia donde cada fila solo conoce a su jefe directo.
- **Árbol regional.** Cada sucursal tiene 2 empleados, así que por sucursal el árbol tendría un solo nivel. Se arma con los empleados reales de Argentina, Chile y Ecuador, más un puesto nuevo, la Dirección Regional (#1001), que no existe en Musa.
- **Auditoría.** Siete nombres aparecen con dos `EmpleadoID` y dos cargos distintos, por ejemplo Carlos García #1 Gerente y #21 Vendedor Senior. El árbol usa IDs, nunca nombres.
- **Recursión donde hay ramas** (dibujar, descendientes, `SumarRama`). **Un `while` donde hay una cadena** (`Ancestros`, `Ruta`).
- **Invariante.** `Organigrama.Crear` rechaza jefes inexistentes (la FK), a quien se reporta a sí mismo (un CHECK) y los ciclos. Sin esa guardia la recursión no termina, y un `StackOverflowException` no se puede atrapar en .NET.
- **Puente a SQL.** Caso base ↔ miembro ancla, llamada recursiva ↔ miembro recursivo, `nivel + 1` ↔ columna `Nivel`, guardia ↔ `MAXRECURSION`. La CTE completa queda como práctica en SQLDeep.

`OrganigramaEnMemoria` vive en memoria aunque se use `MUSA_CONN`: la base no tiene `JefeID` y el demo nunca escribe en ella.
