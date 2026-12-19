# Contratos de entes externos

Respuestas de proveedores que no controlamos, usadas por la escena 15 y por `EnteExternoTests`.
Se incrustan en el ensamblado (`EmbeddedResource`), así la escena y las pruebas corren **sin red**.

| Archivo | Origen | ¿Real? |
|---|---|---|
| `restcountries-v3.1-deprecada.json` | `GET https://restcountries.com/v3.1/alpha/cl` → `301` → `https://files-03.restcountries.com/countries.00/legacy.json`, grabado el **2026-12-19** | **Sí**, byte a byte |
| `restcountries-v3.1-formato-historico.json` | Reconstruido a mano con la forma que tenía la v3.1 (`name.common`, `cca2`, `subregion`, `currencies`) antes de ser retirada | **No**: no se pudo grabar porque la versión ya no existe |

Regla: cuando un proveedor cambie, se **graba** su respuesta nueva aquí y las pruebas dicen qué se rompió. Un archivo reconstruido se marca como tal; nunca se presenta como grabado.

La v5 de REST Countries exige cuenta y API key (`Authorization: Bearer …`, 1.000 peticiones/mes en el plan gratuito). Su forma no está grabada y el adaptador no la adivina.

## Hormonas grabadas (escena 33)

`hormona-*.v0.json` son los cuerpos **exactos** que publicaba `BusRabbitMq` en la escena 30 (`System.Text.Json` con
`IncludeFields`), generados con ese mismo serializador, no escritos a mano. Los `EventoId` son fijos para poder compararlos.
Se conservan porque un mensaje así puede seguir en una cola cuando se despliega el lector nuevo: v1 tiene que entenderlos.
Fíjate en dos defectos del contrato implícito: `Item1`/`Item2` en vez de nombres, y `TotalConMoneda`, una propiedad
calculada que viajaba solo porque el contrato era el tipo de C#.
