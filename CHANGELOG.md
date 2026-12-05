# Historial de cambios

## 2026-12-05

### Segunda etapa de desarrollo

- Se integraron Tabler y sus iconos en un layout Angular con navegación, preferencias y estado del sistema.
- Se habilitaron tipos y plantillas estrictas, rutas de carga diferida y prerenderizado para el panel y el estado.
- Se organizó la solución .NET en API, Application, Domain e Infrastructure, con EF Core para SQL Server.
- Se sustituyó WeatherForecast por un endpoint técnico y health checks de liveness y readiness. Angular consume el endpoint por el proxy de desarrollo o mediante el origen local autorizado.
- Se añadieron CI de frontend y backend, configuración de SonarQube y las guías de base de datos, diseño, calidad y CI.

### Captura inicial

- Se versionaron la solución ASP.NET Core, la aplicación Angular y la copia del código fuente de Tabler con sus licencias.
- Se incorporaron reglas de exclusión para dependencias descargadas, compilaciones, archivos locales de editores y archivos sensibles.

### Configuración de desarrollo

- Se añadió Swagger UI al documento OpenAPI existente y se habilitó la redirección de la raíz en `Development`.
- Se configuraron perfiles de inicio HTTP y HTTPS para abrir Swagger cuando el iniciador admite `launchBrowser`.
- Se documentaron la arquitectura, los requisitos, la ejecución local, las dependencias, Tabler y las herramientas utilizadas.
- Se verificaron la API en desarrollo y producción, Angular en modo de desarrollo, el servidor Express del build y las pruebas unitarias existentes.
