# Backend ASP.NET Core

La solución `backend/cmmcBackend/CMMC.slnx` compila cuatro proyectos con `net11.0`. `CMMC.API` hospeda los endpoints técnicos, Problem Details y Swagger. El caso de uso y la conectividad SQL tienen implementaciones separadas. [Arquitectura](ARCHITECTURE.md)

| Perfil | Direcciones | Entorno |
|---|---|---|
| `http` | `http://localhost:5268` | `Development` |
| `https` | `https://localhost:7268` y `http://localhost:5268` | `Development` |

`CMMC.API/Properties/launchSettings.json` define los perfiles. HTTPS requiere un certificado válido para `localhost`. `appsettings.Development.json` declara los orígenes exactos `https://localhost:4200` y `https://localhost:4000` para el navegador. Las rutas `/api` exigen HTTPS.

La política CORS admite credenciales para esos orígenes, los métodos `GET`, `POST`, `PUT`, `PATCH` y `DELETE` y los encabezados `Content-Type`, `Authorization` y `X-CMMC-CSRF`. Expone `X-Correlation-ID`. Los preflights HTTPS se resuelven después del routing y antes de JWT, el limitador y la autorización. El tráfico HTTP de `/api` se rechaza sin redirigir las solicitudes de autenticación. El navegador usa normalmente los proxies locales de mismo origen. [Frontend](FRONTEND.md)

La API registra errores con el logging del framework y produce Problem Details en errores HTTP manejados. Health checks, estado técnico, Swagger y OpenAPI se mapean solo en `Development`. La consulta de estado requiere `SystemStatus.Read`. [API](API.md) · [Conexión SQL](DATABASE.md)

El readiness y el estado del sistema usan el mismo contrato de conectividad, que se implementa con `CmmcDbContext`. La comprobación de SQL tiene un límite de cuatro segundos.
