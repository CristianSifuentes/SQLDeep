# Revisión · Ejercicio 81 · Calendario con CTE recursiva

- **Archivo de práctica:** `sqlserver/Nivel Muy avanzado · 81–100/081_calendario_con_cte_recursiva.sql`
- **Respuesta:** `ejercicios/respuestas_tsql_musa.pdf`, ejercicio 81 (no la mires hasta terminar)
- **Estado:** 🟡 en progreso

## Enunciado
> Sin tablas auxiliares, genera con una CTE recursiva todos los días de diciembre de 2024 y muestra para cada día: día de la semana en español, pedidos y ventas (sin cancelados), incluidos los días sin ventas.

---

## Revisión 1 · 2026-12-14

### Consulta revisada
```sql
SELECT *
FROM pedidos
WHERE (FechaPedido >= cast('2024-12-01' as datetime2)
  AND FechaPedido < cast('2024-12-31' as datetime2))
  and Estado != 'Cancelado';
```

**Veredicto:** vas **bien**. Esta consulta resuelve una parte, qué pedidos cuentan. Faltan el calendario y unir las dos cosas.

### ✅ Lo que está bien
- Usas un rango `>=` / `<` en vez de `BETWEEN`. Es la forma correcta cuando la columna guarda fecha **y hora**.
- `Estado != 'Cancelado'` cumple con lo de "sin cancelados".

### 🔍 Lo que hay que revisar
1. **El límite superior.** ¿Tu rango incluye un pedido hecho el 31 de diciembre a las 10:00? En tu base existe uno así.
   - Pista: con `<`, el límite tiene que ser el primer instante que **no** quieres incluir.
2. **`SELECT *` devuelve pedidos sueltos,** pero el ejercicio pide **una fila por día** con la cantidad de pedidos y el total vendido.
   - Piensa qué columna agrupar y cómo quitarle la hora a `FechaPedido`.

### 🧪 Sobre el intento de CTE recursiva (más arriba en el archivo)
```sql
with pdos_fechas as (
select cast('2024-12-01' as date) as fecha
   UNION ALL
select DATEADD(day, 1, FechaPedido) from Pedidos
    where FechaPedido < '2024-12-31' and FechaPedido >= '2024-01-31'
)
...
```
3. **La parte después del `UNION ALL` lee de `Pedidos`, no de `pdos_fechas`,** así que la CTE no se está llamando a sí misma.
   - Compáralo con tu ejemplo comentado `select n + 1 from ... where n < 5`: ahí está el patrón.
   - Para el calendario no necesitas ninguna tabla, solo la fecha anterior más un día.
4. **Detalle aparte:** en el ejemplo `CtsFromPais1`, la consulta principal vuelve a leer de `Clientes`, no de la CTE. Funciona, pero la CTE nunca se usa.

### 💡 Pistas para armarlo
- **Dos piezas:**
  - (A) los 31 días, generados con la recursiva;
  - (B) las ventas agrupadas por día, que es en lo que se convierte la consulta revisada.
  - Las dos pueden ir en el mismo `WITH`, separadas por coma.
- **"Incluidos los días sin ventas"** te indica qué pieza va a la izquierda y qué tipo de JOIN usar. Luego piensa qué mostrar cuando un día no tiene ventas, en vez de NULL.
- **Día de la semana en español:** busca `DATENAME` junto con `SET LANGUAGE`, o `FORMAT` con una cultura como `'es-ES'`.
- **`MAXRECURSION`:** 31 días caben en el límite por defecto (100), así que no es obligatorio. Vale la pena que veas qué pasaría con un año entero.

### ☑ Checklist para la próxima versión
- [ ] Límite superior del rango corregido
- [ ] Ventas agrupadas por día (sin la hora)
- [ ] CTE recursiva que se llama a sí misma y genera los 31 días
- [ ] JOIN que conserva los días sin ventas
- [ ] Días sin ventas muestran un valor en vez de NULL
- [ ] Día de la semana en español
- [ ] Probado: ¿qué pasa con `MAXRECURSION` si generas un año?

---

<!-- Revisión 2: copia la estructura de arriba (consulta, veredicto, bien, revisar, pistas, checklist) -->
