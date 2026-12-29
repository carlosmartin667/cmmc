# Seguridad

Reporta un problema por un canal privado al mantenedor. Incluye el commit afectado, el alcance y una descripción mínima que permita confirmar el problema. [Seguridad del repositorio](https://github.com/carlosmartin667/cmmc/security)

## Secretos y configuración

- Usa User Secrets, variables de entorno o un almacén autorizado para las credenciales. Para una publicación expresamente autorizada, revisa el diff preparado antes de enviarlo.
- Mantén certificados privados, tokens de SonarQube y archivos de análisis fuera de Git. Rota cualquier secreto publicado accidentalmente.
- Prefiere autenticación integrada de Windows para SQL Server local. [Configuración SQL](docs/DATABASE.md)

## Superficie actual

La API y el frontend escuchan en loopback durante el desarrollo. Los endpoints técnicos, Swagger y OpenAPI se mapean en `Development`. Los endpoints de aplicación requieren HTTPS y CORS especifica orígenes completos. JWT Bearer autentica la API y la base decide los permisos, las sesiones y el alcance. [API y salud](docs/API.md) · [Autorización](docs/AUTHORIZATION.md)

La cookie de renovación se restringe al flujo de autenticación, con protección CSRF por origen y encabezado. Las rutas privadas se renderizan en el navegador. SonarQube conserva su acceso local y CI limita los secretos de análisis a ejecuciones manuales autorizadas. [Autenticación](docs/AUTHENTICATION.md) · [CI](docs/CI-CD.md)

El restablecimiento de contraseña exige JWT, una sesión vigente, permiso y alcance administrativo sobre la cuenta. La contraseña temporal obliga a cambiarla en el siguiente ingreso. La operación revoca las sesiones anteriores y se audita con los identificadores permitidos. [Administración de usuarios](docs/USERS.md)
