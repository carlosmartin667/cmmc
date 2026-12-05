# CMMC

CMMC es un proyecto inicial con un frontend Angular 22 y una API ASP.NET Core con .NET 11. La API ofrece un endpoint de ejemplo y documentación interactiva en desarrollo. El código fuente de Tabler se conserva como referencia visual en `frontend/template/tabler/`.

## Inicio rápido

Instala Git, el SDK de .NET 11 y una versión de Node.js compatible con Angular 22. El entorno probado usó .NET SDK 11.0.100, Node.js 26.13.1 y npm 12.2.3. Los comandos siguientes se ejecutan en terminales separadas desde la raíz del repositorio. [Preparación y solución de problemas](docs/SETUP.md)

**API**

```powershell
Set-Location backend/cmmcBackend
dotnet restore cmmcBackend.slnx
dotnet run --project cmmcBackend/cmmcBackend.csproj --launch-profile http
```

**Frontend**

```powershell
Set-Location frontend/cmmcFrontend
npm ci
npm start
```

| Servicio | URL local |
|---|---|
| Frontend de desarrollo | [http://localhost:4200/](http://localhost:4200/) |
| API de ejemplo | [http://localhost:5268/WeatherForecast](http://localhost:5268/WeatherForecast) |
| Swagger UI | [http://localhost:5268/swagger](http://localhost:5268/swagger) |
| OpenAPI | [http://localhost:5268/openapi/v1.json](http://localhost:5268/openapi/v1.json) |
| Swagger UI con el perfil HTTPS | [https://localhost:7268/swagger](https://localhost:7268/swagger) |

## Documentación

| Tema | Documento |
|---|---|
| Preparación, compilación y ejecución | [SETUP](docs/SETUP.md) |
| Estructura y límites de los componentes | [ARCHITECTURE](docs/ARCHITECTURE.md) |
| Angular, prerenderizado y Express | [FRONTEND](docs/FRONTEND.md) |
| ASP.NET Core y perfiles de inicio | [BACKEND](docs/BACKEND.md) |
| Endpoint, Swagger y OpenAPI | [API](docs/API.md) |
| Origen, licencia y estado de Tabler | [TEMPLATE](docs/TEMPLATE.md) |
| Versiones y dependencias | [DEPENDENCIES](docs/DEPENDENCIES.md) |
| Herramientas y auditoría del entorno | [TOOLS](docs/TOOLS.md) |
| Estado y próximos pasos técnicos | [ROADMAP](docs/ROADMAP.md) |

[Contribuciones](CONTRIBUTING.md) · [Seguridad](SECURITY.md) · [Historial](CHANGELOG.md) · [Instrucciones para agentes](AGENTS.md)
