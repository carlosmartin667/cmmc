# CMMC

CMMC reúne Angular 22 con Tabler y una API ASP.NET Core .NET 11 con Identity, JWT, permisos, jerarquías y auditoría. EF Core 11 usa SQL Server en desarrollo local y PostgreSQL en la configuración para Vercel.

Development tiene la migración de EF y diez cuentas de prueba en Neon. La API de Preview superó las comprobaciones de disponibilidad y Angular cargó en Chrome. Falta comprobar el inicio de sesión desde la interfaz desplegada. [Estado y comprobaciones](docs/DEPLOYMENT.md) · [Acceso a las cuentas](docs/USERS.md)

El ingreso admite nombre de usuario o correo. El restablecimiento de contraseña se realiza desde la administración autorizada. [Autenticación y sesiones](docs/AUTHENTICATION.md)

El desarrollo y la validación se realizan localmente. Los commits y cualquier escritura en Git o GitHub requieren autorización expresa para los cambios concretos. [Reglas del proyecto](AGENTS.md#git-y-github)

## Inicio rápido

Usa .NET SDK **11.0.100**, Node.js **26.13.1** y npm **12.2.3**. Ejecuta los bloques en terminales separadas desde la raíz. Prepará la conexión, el certificado local y el acceso inicial antes de abrir el panel. [Configuración del entorno](docs/SETUP.md) · [Primer acceso](docs/AUTHENTICATION.md)

La API puede iniciarse con SQL Server detenido. Liveness comprueba que el host responde y readiness devuelve `503` hasta que EF Core pueda abrir la conexión. El acceso privado requiere una sesión válida en SQL Server. [Contrato de la API](docs/API.md)

```powershell
Set-Location backend/cmmcBackend
dotnet restore CMMC.slnx
dotnet run --project CMMC.API --launch-profile https
```

```powershell
Set-Location frontend/cmmcFrontend
npm ci
npm start
```

| Servicio | Dirección |
|---|---|
| Panel | [Ingreso Angular](https://localhost:4200/ingresar) · [Ingreso Express](https://localhost:4000/ingresar) |
| Estado del sistema | [Estado Angular](https://localhost:4200/estado) |
| Estado de la API | [Estado autenticado](https://localhost:7268/api/system/status) |
| Disponibilidad | [Live](https://localhost:7268/health/live) · [Ready](https://localhost:7268/health/ready) |
| Swagger y OpenAPI | [Swagger](https://localhost:7268/swagger) · [OpenAPI JSON](https://localhost:7268/openapi/v1.json) |

## Documentación

| Tema | Documento |
|---|---|
| Entorno y ejecución | [SETUP](docs/SETUP.md) |
| Estructura y responsabilidades | [ARCHITECTURE](docs/ARCHITECTURE.md) |
| Angular, Express y pruebas | [FRONTEND](docs/FRONTEND.md) |
| Backend, configuración y perfiles | [BACKEND](docs/BACKEND.md) |
| Contrato de la API | [API](docs/API.md) |
| SQL Server y Entity Framework Core | [DATABASE](docs/DATABASE.md) |
| Modelo SQL y migraciones | [DATABASE-MODEL](docs/DATABASE-MODEL.md) |
| Autenticación y sesiones | [AUTHENTICATION](docs/AUTHENTICATION.md) |
| Roles y permisos | [AUTHORIZATION](docs/AUTHORIZATION.md) |
| Administración de usuarios | [USERS](docs/USERS.md) |
| Jerarquía organizacional | [HIERARCHY](docs/HIERARCHY.md) |
| Auditoría y logging | [AUDIT](docs/AUDIT.md) · [LOGGING](docs/LOGGING.md) |
| Tabler y licencias | [TEMPLATE](docs/TEMPLATE.md) |
| Componentes, temas y accesibilidad | [DESIGN-SYSTEM](docs/DESIGN-SYSTEM.md) |
| Versiones y dependencias | [DEPENDENCIES](docs/DEPENDENCIES.md) |
| Análisis y resultados | [SONARQUBE](docs/SONARQUBE.md) |
| GitHub Actions | [CI-CD](docs/CI-CD.md) |
| Herramientas utilizadas | [TOOLS](docs/TOOLS.md) |
| Estado y trabajo pendiente | [ROADMAP](docs/ROADMAP.md) |

[Contribuciones](CONTRIBUTING.md) · [Seguridad](SECURITY.md) · [Historial](CHANGELOG.md) · [Instrucciones para agentes](AGENTS.md)
