# CMMC

CMMC reúne un panel Angular 22 con el sistema visual de Tabler y una API ASP.NET Core .NET 11. La pantalla de estado consulta la disponibilidad de la API y de la base SQL Server `cmmcDB`. El proyecto funciona en desarrollo local y mantiene fuera de esta etapa la autenticación de usuarios y el despliegue público.

## Inicio rápido

Usa .NET SDK **11.0.100**, Node.js **26.13.1** y npm **12.2.3**. Ejecuta los bloques en terminales separadas desde la raíz. Para comprobar el estado positivo de SQL Server, prepara primero la base y configura la conexión. [Configuración del entorno](docs/SETUP.md) · [Base de datos](docs/DATABASE.md)

```powershell
Set-Location backend/cmmcBackend
dotnet restore CMMC.slnx
dotnet run --project CMMC.API --launch-profile http
```

```powershell
Set-Location frontend/cmmcFrontend
npm ci
npm start
```

| Servicio | Dirección |
|---|---|
| Panel | [http://localhost:4200/](http://localhost:4200/) |
| Estado del sistema | [http://localhost:4200/estado](http://localhost:4200/estado) |
| Estado de la API | [http://localhost:5268/api/system/status](http://localhost:5268/api/system/status) |
| Disponibilidad | [Live](http://localhost:5268/health/live) · [Ready](http://localhost:5268/health/ready) |
| Swagger y OpenAPI | [Swagger HTTP](http://localhost:5268/swagger) · [Swagger HTTPS](https://localhost:7268/swagger) · [OpenAPI JSON](http://localhost:5268/openapi/v1.json) |

## Documentación

| Tema | Documento |
|---|---|
| Entorno y ejecución | [SETUP](docs/SETUP.md) |
| Estructura y responsabilidades | [ARCHITECTURE](docs/ARCHITECTURE.md) |
| Angular, Express y pruebas | [FRONTEND](docs/FRONTEND.md) |
| Backend, configuración y perfiles | [BACKEND](docs/BACKEND.md) |
| Contrato de la API | [API](docs/API.md) |
| SQL Server y Entity Framework Core | [DATABASE](docs/DATABASE.md) |
| Tabler y licencias | [TEMPLATE](docs/TEMPLATE.md) |
| Componentes, temas y accesibilidad | [DESIGN-SYSTEM](docs/DESIGN-SYSTEM.md) |
| Versiones y dependencias | [DEPENDENCIES](docs/DEPENDENCIES.md) |
| Análisis y resultados | [SONARQUBE](docs/SONARQUBE.md) |
| GitHub Actions | [CI-CD](docs/CI-CD.md) |
| Herramientas utilizadas | [TOOLS](docs/TOOLS.md) |
| Estado y trabajo pendiente | [ROADMAP](docs/ROADMAP.md) |

[Contribuciones](CONTRIBUTING.md) · [Seguridad](SECURITY.md) · [Historial](CHANGELOG.md) · [Instrucciones para agentes](AGENTS.md)
