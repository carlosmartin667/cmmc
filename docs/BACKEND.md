# Backend ASP.NET Core

La solución `backend/cmmcBackend/CMMC.slnx` compila cuatro proyectos con `net11.0`. `CMMC.API` hospeda los endpoints técnicos, Problem Details y Swagger. El caso de uso y la conectividad SQL tienen implementaciones separadas. [Arquitectura](ARCHITECTURE.md)

| Perfil | Direcciones | Entorno |
|---|---|---|
| `http` | `http://localhost:5268` | `Development` |
| `https` | `https://localhost:7268` y `http://localhost:5268` | `Development` |

`CMMC.API/Properties/launchSettings.json` define los perfiles. Los iniciadores compatibles con `launchBrowser` abren Swagger. HTTPS requiere un certificado válido para `localhost`. `appsettings.Development.json` declara los orígenes `http://localhost:4200` y `http://localhost:4000` para solicitudes `GET`. El proxy de Angular permite operar en el mismo origen durante `ng serve`.

La API registra errores con el logging del framework y produce Problem Details en errores HTTP manejados. Health checks y endpoints de estado se mapean solo en `Development`. Los endpoints devuelven datos operativos mínimos. [API](API.md) · [Conexión SQL](DATABASE.md)
