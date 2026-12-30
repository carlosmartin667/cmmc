# API, OpenAPI y Swagger

Swagger UI en `/swagger/index.html` y OpenAPI en `/openapi/v1.json` están disponibles en Development local y Preview de dev. Vercel protege el acceso a Preview. Los endpoints de aplicación en la nube requieren el proxy autenticado, además del control de identidad y permisos. Live y ready se atienden directamente en el backend. [Seguridad](SECURITY.md)

| Método y ruta | Respuesta en desarrollo |
|---|---|
| `GET /api/system/status` | `200` con el estado de la API, la base y el sistema para una sesión con `SystemStatus.Read` |
| `GET /health/live` | `200` si el host responde |
| `GET /health/ready` | `200` si EF Core alcanza `cmmcDB`, o `503` si no puede verificar la conexión |
| `GET /` | `302` hacia `/swagger/index.html` |
| `GET /swagger` | Swagger UI |
| `GET /openapi/v1.json` | Documento OpenAPI 3.2 |

La comprobación del sistema carece de parámetros y cuerpo. Devuelve `api`, `database` y `overall` con valores `available` o `unavailable`. `checkedAtUtc` contiene la marca ISO 8601 generada por el servidor. El cliente mide de forma independiente el tiempo de respuesta y muestra la base como sin comprobar si la API no responde. El endpoint envía `Cache-Control: no-store`.

El estado protegido requiere una sesión validable. Si la comprobación de base falla después de validar esa sesión, el estado devuelve `api: available`, `database: unavailable` y `overall: unavailable`. Los health checks permiten distinguir el host activo (`200` de liveness) de una conexión SQL indisponible (`503` de readiness).

Swagger UI consume el documento de ASP.NET Core. En Swagger selecciona la operación, **Try it out** y **Execute**. Las solicitudes en `CMMC.API.http` sirven de referencia. La respuesta de estado reemplazó el ejemplo `WeatherForecast`.

En `Production` las rutas técnicas de la tabla devuelven `404`. [Perfiles de inicio](BACKEND.md)

## Rutas de seguridad

Las rutas `/api` exigen HTTPS. Una solicitud protegida recibe `401` si falta autenticación y `403` si la cuenta autenticada carece de permisos. Los recursos fuera de alcance pueden responder `404`. Los errores usan Problem Details. Swagger publica el esquema Bearer y los permisos de las políticas declaradas.

| Recurso | Métodos y rutas |
|---|---|
| Acceso público | `POST /api/auth/login`, `/refresh`, `/2fa/verify` |
| Cuenta | `GET /api/auth/me`, `POST /api/auth/logout`, `/logout-all`, `/change-password` |
| Segundo factor | `POST /api/auth/2fa/setup`, `/enable`, `/disable`, `/recovery-codes` |
| Usuarios | `GET /api/users`, `GET /api/users/{id}`, `POST /api/users`, `PUT /api/users/{id}` |
| Administración de usuario | `PATCH /api/users/{id}/status`, `PUT /api/users/{id}/roles`, `/manager`, `/permissions`, `POST /api/users/{id}/reset-password` |
| Lecturas de usuario | `GET /api/users/hierarchy`, `/api/users/{id}/subordinates`, `/api/users/{id}/permissions`, `/api/users/{id}/sessions` |
| Roles | `GET /api/roles`, `GET /api/roles/{id}`, `POST /api/roles`, `PUT /api/roles/{id}`, `PATCH /api/roles/{id}/status` |
| Concesiones e historial | `GET /api/permissions`, `GET /api/roles/{id}/permissions`, `/members`, `/history`, `PUT /api/roles/{id}/permissions` |
| Sesiones | `GET /api/sessions`, `DELETE /api/sessions/{id}` |
| Auditoría | `GET /api/audit`, `/api/audit/{id}`, `/api/audit/me`, `/api/audit/users/{id}`, `/api/audit/statistics`, `/api/audit/export` |
| Configuración | `GET /api/settings`, `PUT /api/settings` |

La paginación usa `offset` y `limit`. Login responde `202` con un desafío cuando hace falta TOTP. Para login, verificación de acceso TOTP, refresh y logout, Swagger requiere ingresar `X-CMMC-CSRF: 1` cuando se construye una solicitud manual y el navegador envía el origen. [Autenticación](AUTHENTICATION.md) · [Auditoría](AUDIT.md)

El login admite acceso anónimo. Responde `401` cuando Identity rechaza el ingreso y `429` al alcanzar el límite de solicitudes. Un origen o encabezado CSRF no autorizado devuelve `403`. Una solicitud inválida devuelve `400` y un firmante JWT indisponible devuelve `503`.
