# Backend ASP.NET Core

La solución está en `backend/cmmcBackend/cmmcBackend.slnx` y contiene un proyecto Web API con destino `net11.0`. `Program.cs` configura el host, los controladores y, en desarrollo, las rutas de documentación. `WeatherForecastController` y `WeatherForecast` forman el ejemplo incluido.

## Perfiles locales

| Perfil | Direcciones | Entorno |
|---|---|---|
| `http` | `http://localhost:5268` | `Development` |
| `https` | `https://localhost:7268` y `http://localhost:5268` | `Development` |

`Properties/launchSettings.json` define ambos perfiles. Visual Studio y otros iniciadores que respetan `launchBrowser` abren `swagger`. Al iniciar desde una terminal, usa la URL del perfil si el navegador no se abre. El perfil HTTPS precisa un certificado de desarrollo válido para `localhost`. [Preparación y comandos](SETUP.md#api)

`appsettings.json` define niveles de logging y `AllowedHosts`. `appsettings.Development.json` define los niveles de logging para desarrollo. La condición `IsDevelopment()` controla la exposición de Swagger y OpenAPI.

El archivo `cmmcBackend.http` contiene una solicitud de ejemplo al endpoint por HTTP. [Contrato de la API](API.md)
