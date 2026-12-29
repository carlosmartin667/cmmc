# Variables por ambiente

| Rama | GitHub Environment | Vercel | Base requerida |
|---|---|---|---|
| dev | Development | Preview limitado a dev | cmmcDB_DEV |
| homo | Homologacion | Preview limitado a homo | cmmcDB_HOMO |
| main | Production | Production | cmmcDB |

## API

- Comunes ya configuradas en Vercel para Preview y Production: `ASPNETCORE_ENVIRONMENT=Production`, `PORT=8080`, `Database__Provider=PostgreSql` y `AllowedHosts` para Vercel y loopback.
- `Deployment__Branch`, `Security__Jwt__Issuer` y `Security__Jwt__Audience` son distintos por rama. Ya se configuraron para main. Usar `urn:cmmc:<rama>` y `cmmc-api-<rama>` respectivamente.
- `Frontend__AllowedOrigins__0` contiene el origen HTTPS exacto del alias de la interfaz, sin barra final. Añadir otros orígenes aprobados con índices sucesivos. Conservar los valores de sistema `VERCEL`, `VERCEL_ENV` y `VERCEL_GIT_COMMIT_REF`.
- Secretos pendientes por ambiente: `ConnectionStrings__CmmcDatabase` pooled de cmmc_api, `Deployment__ProxySecret`, `Security__Jwt__CertificateBase64` y `Security__DataProtection__CertificateBase64`. Generar por separado dos certificados RSA de al menos 3072 bits, vigentes y exportables como PFX sin contraseña en memoria. Guardar la codificación Base64 como secreto. No compartir certificados entre ambientes.
- `Security__Sessions__AccessMinutes`, `IdleMinutes`, `AbsoluteHours` y `RememberDays` bajo la misma sección conservan los valores 15, 30, 8 y 7. `Security__AuthRequestsPerMinute` vale 25 por defecto. Serilog envía JSON a consola con nivel Information y filtra ASP.NET Core y comandos SQL de EF desde Warning.

## Función de proxy del frontend

`CMMC_BRANCH` se configuró para main. En Preview falta la vinculación Git para definirla por rama. `CMMC_BACKEND` lo inyecta el despliegue con la URL HTTPS exacta del backend verificado. Solo en el servidor guardar `CMMC_PROXY_SECRET` igual al secreto del proxy de ese ambiente y `CMMC_PREVIEW_BYPASS` para acceder al backend protegido. Usar al menos 32 bytes aleatorios para el secreto del proxy. Nunca copiar estas variables al código Angular.

## GitHub Actions

Cada Environment restringe las entregas a su rama y tiene CMMC_DEPLOY_ENABLED en false. El workflow solo valida el bloqueo. Las conexiones de Neon corresponden al backend. Mantener las credenciales administrativas fuera de los runners. Para la entrega futura, preparar los identificadores de equipo y proyectos, alias y credenciales de automatización de Vercel en el ambiente correspondiente.
