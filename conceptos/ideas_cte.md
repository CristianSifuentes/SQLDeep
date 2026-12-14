# Ideas: CTE y CTE recursivas en Musa

Lista de ideas para practicar CTE con la base **Musa**. Marca cada una con `[x]` cuando la trabajes.

## Punto de partida
- **Musa no tiene jerarquías.** Ninguna tabla tiene una FK hacia sí misma, así que hoy una CTE recursiva solo sirve para **generar series** (fechas, números), no para recorrer árboles.
- **Ya está en los 100 ejercicios:**
  - CTE: ejercicios 41 (sucursales sobre el promedio) y 100 (reporte final).
  - CTE recursiva: ejercicio 81 (calendario).

---

## 1. CTE normales (se pueden hacer con el modelo actual)

- [ ] **Ticket promedio bien calculado.** El reporte del curso da **534.92** porque promedia por línea de detalle. El correcto es **1596.72**, el promedio **por pedido**.
  - Paso 1: una CTE que suma el total de cada pedido.
  - Paso 2: promediar esos totales.
  - Es la mejor para empezar, porque corrige un error real.

- [ ] **CTE encadenadas, como un pipeline.**
  - `VentasMes` → `ConCrecimiento` (con `LAG`) → meses que cayeron.
  - Muestra cómo cada paso tiene nombre, frente a anidar subconsultas.

- [ ] **Usar la misma CTE dos veces.**
  - Ventas por sucursal comparadas con el promedio de esas mismas ventas (como el ejercicio 41).
  - Con subconsultas habría que repetir el cálculo.

- [ ] **Auditoría: empleado de otra sucursal.**
  - En **190 de 200** pedidos, el empleado pertenece a otra sucursal distinta a la del pedido.
  - CTE `PedidosConEmpleado` para que la consulta sea legible.

- [ ] **Clientes frecuentes.**
  - CTE con los pedidos de 2024 por cliente y después el filtro "más de 3".
  - Resultado esperado: clientes **81** (4 pedidos) y **100** (6 pedidos).
  - Enseña que una CTE funciona como un `HAVING` con nombre.

---

## 2. CTE recursivas sin cambiar el modelo

- [ ] **Calendario para ver huecos.**
  - Los pedidos van del 2023-01-05 al 2024-12-31 (24 meses) y hay muchos días sin ventas: en enero de 2023 solo hubo 7 días con pedidos.
  - Generar todos los días con la recursiva y hacer `LEFT JOIN` con `Pedidos` para ver los días en cero.
  - Recordar `OPTION (MAXRECURSION 0)`: por defecto el límite es 100 niveles.

- [ ] **Expandir la cantidad.**
  - Una línea de `DetallePedidos` con `Cantidad = 3` pasa a ser 3 filas.
  - Uso real: un certificado de autenticidad o una etiqueta de envío por cada obra.

- [ ] **Cuotas o seguimiento de envío.**
  - Desde `FechaPedido`, generar N fechas: cuotas mensuales de una obra cara, o fechas de seguimiento.

---

## 3. CTE recursivas que requieren cambiar el modelo

> ⚠ Antes de hacer estas hay que decidir el cambio en el modelo (tablas, CSV y scripts de SQL Server y PostgreSQL).

| Idea | Qué agrega | Por qué es didáctica |
|---|---|---|
| **Árbol de categorías** ⭐ | `Categorias.CategoriaPadreID` | Arte → Pintura → Óleo, Acuarela, Acrílico. Hoy "Pintura" mezcla óleos, acuarelas, acrílicos, carboncillos y pasteles. Permite el breadcrumb "Arte > Pintura > Óleo" y sumar ventas por rama, como la navegación de Farfetch. |
| **Organigrama** | `Empleados.JefeID` | Los cargos ya forman una escalera: Gerente de Sucursal → Jefe de Ventas → Vendedor Senior → Vendedor Junior (más Asesor de Cliente y Cajero). Pero cada sucursal tiene solo 2 empleados: el árbol sale poco profundo, salvo que se arme a nivel nacional. |
| **Referidos** | `Clientes.ReferidoPorID` | ¿Quién trajo a quién? Cadenas de referidos y ventas generadas por cada red. |
| **Ubicaciones** | Una tabla Continente → País → Ciudad → Sucursal | Hoy esa jerarquía está repartida en columnas. Sirve para comparar el modelo plano con el jerárquico. |

- [ ] Árbol de categorías (recomendado como primera)
- [ ] Organigrama
- [ ] Referidos
- [ ] Ubicaciones

### Qué practicar con cualquier jerarquía
- Nivel de cada nodo (`Nivel + 1` en la parte recursiva).
- Ruta completa como texto: `CAST(Ruta + ' > ' + Nombre AS NVARCHAR(400))`.
- Todos los descendientes de un nodo y todos los ancestros (recorrer hacia abajo y hacia arriba).
- Sumar ventas por rama: un nodo acumula lo de todos sus hijos.
- Detectar ciclos (un nodo que termina siendo su propio ancestro) y el error de `MAXRECURSION`.
- En PostgreSQL: `WITH RECURSIVE` (en SQL Server basta `WITH`).
