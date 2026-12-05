# API, OpenAPI y Swagger

## Endpoint disponible

| Método y ruta | Entrada | Respuesta |
|---|---|---|
| `GET /WeatherForecast` | Sin parámetros ni cuerpo | `200 OK` con cinco registros de muestra en JSON |

Cada registro contiene `date` en formato `YYYY-MM-DD`, `temperatureC` y `temperatureF` como enteros y `summary` como texto o `null`. La fecha parte del día siguiente a la fecha local del servidor. La temperatura y el resumen se generan en cada llamada. `POST /WeatherForecast` devuelve `405 Method Not Allowed`.

## Documentación en desarrollo

| Ruta | Resultado |
|---|---|
| `/` | `302 Found` hacia `/swagger/index.html` |
| `/swagger` | Entrada a Swagger UI |
| `/openapi/v1.json` | Documento generado en OpenAPI 3.2 |

Swagger UI carga el mismo documento que genera `Microsoft.AspNetCore.OpenApi`. La interfaz muestra la operación, el esquema y sus respuestas a partir de ese contrato. Para ejecutar el ejemplo, abre `GET /WeatherForecast`, selecciona **Try it out** y luego **Execute**. ASP.NET Core sirve los recursos de Swagger desde el mismo host. [Guía de Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/using-openapi-documents?view=aspnetcore-11.0)

En `Production`, la raíz y las rutas de Swagger y OpenAPI devuelven `404`. El controlador de ejemplo sigue disponible. [Perfiles y direcciones](BACKEND.md#perfiles-locales)
