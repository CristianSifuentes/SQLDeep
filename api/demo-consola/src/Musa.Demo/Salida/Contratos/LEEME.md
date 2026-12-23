# Contratos de entes externos

Respuestas de proveedores que no controlamos, usadas por la escena 15 y por `EnteExternoTests`.
Se incrustan en el ensamblado (`EmbeddedResource`), así la escena y las pruebas corren **sin red**.

| Archivo | Origen | ¿Real? |
|---|---|---|
| `restcountries-v3.1-deprecada.json` | `GET https://restcountries.com/v3.1/alpha/cl` → `301` → `https://files-03.restcountries.com/countries.00/legacy.json`, grabado el **2026-12-19** | **Sí**, byte a byte |
| `restcountries-v3.1-formato-historico.json` | Reconstruido a mano con la forma que tenía la v3.1 (`name.common`, `cca2`, `subregion`, `currencies`) antes de ser retirada | **No**: no se pudo grabar porque la versión ya no existe |

Regla: cuando un proveedor cambie, se **graba** su respuesta nueva aquí y las pruebas dicen qué se rompió. Un archivo reconstruido se marca como tal; nunca se presenta como grabado.

La v5 de REST Countries exige cuenta y API key (`Authorization: Bearer …`, 1.000 peticiones/mes en el plan gratuito). Su forma no está grabada y el adaptador no la adivina.

## Hormonas grabadas (escenas 33 y 36)

Se mudaron a `src/Musa.Contratos/Grabaciones/` (escena 36): son parte del contrato, y cualquier consumidor, en cualquier
proceso, tiene que poder probar que las entiende. Aquí quedan solo las respuestas grabadas de entes externos.
