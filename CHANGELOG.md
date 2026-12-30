# Historial de cambios

## Development en validación

- Se aplicó el esquema EF de PostgreSQL en Neon dev y se verificaron las diez identidades a través de Kestrel local. La autenticación de los cinco roles, TOTP y sesiones persistentes se probaron en PostgreSQL temporal.
- Se añadieron pruebas .NET, Angular y Node, controles del proxy, documentación para dev y entrega por revisión aprobada. Se actualizó la dependencia transitiva minimatch tras la auditoría de npm.
- Las comprobaciones remotas y de publicación se registran en [Despliegue](docs/DEPLOYMENT.md).

## Sin publicar

- Se incorporaron Npgsql 11 y migraciones independientes para PostgreSQL. SQL Server conserva su historial y sigue como proveedor local.
- Se prepararon una imagen Linux de ASP.NET Core, un proxy HTTPS para Angular y un flujo de promoción de tres ambientes con migración condicionada a la revisión del SQL.
- El backend admite certificados por ambiente, claves protegidas en PostgreSQL, límites de autenticación compartidos y alta explícita de las cuentas iniciales.
- Se actualizaron los paquetes Microsoft afectados por avisos de seguridad a 11.0.1. [Validación y pendientes](docs/DEPLOYMENT.md)

## 2026-12-09

### Mensajes de inicio de sesión

- El formulario diferencia un rechazo de credenciales, una sesión expirada, el límite de solicitudes y los errores de comunicación o del servidor.
- El formulario de cambio obligatorio permite cerrar sesión y conserva el cambio pendiente para el siguiente ingreso.

### Acceso local por HTTPS

- Angular y Express usan `/api` bajo su propio origen HTTPS. Los proxies validan el certificado de la API.
- Los comandos locales cargan el par de certificados de desarrollo para arrancar sin argumentos SSL manuales.

### Retiro del correo transaccional

- Se eliminaron el envío de correo, la confirmación de direcciones y la recuperación pública de contraseña, junto con sus vistas y configuración.
- El correo permanece como dato de cuenta e identificador de ingreso. El restablecimiento administrativo conserva el cambio obligatorio de contraseña, la revocación de sesiones y la auditoría.
- Los cambios de Git y GitHub requieren autorización expresa por tarea. La entrega predeterminada es local.

## 2026-12-06

### Correo transaccional

- Se configuró Gmail SMTP sobre STARTTLS y se añadió un comando interactivo para guardar las credenciales en User Secrets.
- Se incorporaron cinco plantillas HTML y texto plano, procesamiento en segundo plano, reintentos limitados y auditoría correlacionada.

## 2026-12-05

### Autenticación, acceso y auditoría

- Se incorporaron Identity, JWT RS256, sesiones con renovación y revocación, contraseña inicial obligatoria y TOTP.
- Se añadieron roles dinámicos, concesiones por rol y usuario, jerarquía, auditoría y configuración autorizada.
- Se aplicó la migración de seguridad a `cmmcDB` tras verificar un backup SQL con checksum.
- Se integraron las pantallas de acceso y administración con Angular y Tabler sobre HTTPS.

### Recuperación de SQL Server y validación

- Se verificó el vencimiento de Enterprise Evaluation en `MSSQLSERVER` y se comprobó la integridad del respaldo en frío antes de abrir el asistente de cambio de edición.
- Se corrigió el timeout HTTP de Angular para que el evento de envío también quede seguido por un plazo de seis segundos de inactividad.
- Los análisis locales de Angular y .NET aprobaron los Quality Gates con cobertura de pruebas auxiliares ejecutadas fuera del repositorio.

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
