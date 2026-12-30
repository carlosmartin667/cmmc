# Variables por ambiente

| Rama | GitHub Environment | Vercel | Base requerida |
|---|---|---|---|
| dev | Development | Preview limitado a dev | cmmcDB_DEV |
| homo | Homologacion | Preview limitado a homo | cmmcDB_HOMO |
| main | Production | Production | cmmcDB |

## API

- Comunes ya configuradas en Vercel para Preview y Production: `ASPNETCORE_ENVIRONMENT=Production`, `PORT=8080`, `Database__Provider=PostgreSql` y `AllowedHosts` para Vercel y loopback.
- `Deployment__Branch`, `Security__Jwt__Issuer` y `Security__Jwt__Audience` son distintos por rama. En Preview se configuraron únicamente para dev. Usar `urn:cmmc:<rama>` y `cmmc-api-<rama>` respectivamente.
- `Frontend__AllowedOrigins__0` contiene el origen HTTPS exacto del alias de la interfaz, sin barra final. Añadir otros orígenes aprobados con índices sucesivos. Conservar los valores de sistema `VERCEL`, `VERCEL_ENV` y `VERCEL_GIT_COMMIT_REF`.
- Secretos sensibles configurados para dev: `ConnectionStrings__CmmcDatabase` pooled de cmmc_api, `Deployment__ProxySecret`, `Security__Jwt__CertificateBase64` y `Security__DataProtection__CertificateBase64`. Generar por separado dos certificados RSA de al menos 3072 bits, vigentes y exportables como PFX sin contraseña en memoria. Guardar la codificación Base64 como secreto. No compartir certificados entre ambientes.
- `Security__Sessions__AccessMinutes`, `IdleMinutes`, `AbsoluteHours` y `RememberDays` bajo la misma sección conservan los valores 15, 30, 8 y 7. `Security__AuthRequestsPerMinute` vale 25 por defecto. Serilog envía JSON a consola con nivel Information y filtra ASP.NET Core y comandos SQL de EF desde Warning.


## Función del frontend

La rama dev recibe `CMMC_BRANCH`, `CMMC_BACKEND`, el secreto compartido `CMMC_PROXY_SECRET` y `CMMC_PREVIEW_BYPASS`. Angular solo incorpora el origen HTTPS público para los enlaces de documentación. La función de Vercel lee las credenciales en el servidor. Restringir cada variable Preview a su rama.

## GitHub Actions

Cada Environment selecciona exclusivamente su rama. Development requiere las variables `FRONTEND_ID`, `BACKEND_ID`, `FRONTEND_ALIAS`, `BACKEND_ALIAS`, `CMMC_SONAR_SHA` y `CMMC_DEPLOY_ENABLED`. Usar los alias como nombres DNS sin esquema. Guardar `VERCEL_BACKEND_TOKEN`, `VERCEL_FRONTEND_TOKEN`, `FRONTEND_BYPASS` y `BACKEND_BYPASS` como secretos del Environment. Eludir la protección de Preview solo en las solicitudes de prueba de la automatización y en el canal interno autorizado del proxy. Conservar aparte los secretos de ejecución de la API en Vercel. Ningún runner requiere contraseñas de Neon.

Cada token de Actions debe estar limitado a su proyecto en Vercel. [Tokens con alcance por proyecto](https://vercel.com/docs/accounts/access-tokens). El alcance del proyecto determina el equipo en las llamadas a la API. Registrar la fecha de caducidad, renovar con un plazo acotado, verificar el próximo push aprobado y revocar el token anterior. Las claves para comprobar Preview se administran por separado.
