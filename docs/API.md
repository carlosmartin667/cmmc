# API, OpenAPI y Swagger

| Método y ruta | Respuesta en desarrollo |
|---|---|
| `GET /api/system/status` | `200` con el estado de la API, la base y el sistema, incluso cuando SQL Server está indisponible |
| `GET /health/live` | `200` si el host responde |
| `GET /health/ready` | `200` si EF Core alcanza `cmmcDB`, o `503` si no puede verificar la conexión |
| `GET /` | `302` hacia `/swagger/index.html` |
| `GET /swagger` | Swagger UI |
| `GET /openapi/v1.json` | Documento OpenAPI 3.2 |

La comprobación del sistema carece de parámetros y cuerpo. Devuelve `api`, `database` y `overall` con valores `available` o `unavailable`. `checkedAtUtc` contiene la marca ISO 8601 generada por el servidor. El cliente mide de forma independiente el tiempo de respuesta y muestra la base como sin comprobar si la API no responde. El endpoint envía `Cache-Control: no-store`.

Swagger UI consume el documento de ASP.NET Core. En Swagger selecciona la operación, **Try it out** y **Execute**. Las solicitudes en `CMMC.API.http` sirven de referencia. La respuesta de estado reemplazó el ejemplo `WeatherForecast`.

En `Production` estas rutas devuelven `404`. [Perfiles de inicio](BACKEND.md)
