# Seguridad

## Reportar un problema

Contacta al mantenedor mediante un canal privado. Usa el reporte privado de GitHub si está habilitado para este repositorio. Incluye el commit afectado, el alcance y los pasos mínimos para observar el problema. Restringe la difusión del informe hasta coordinar la corrección. [Área de seguridad del repositorio](https://github.com/carlosmartin667/cmmc/security)

## Secretos y archivos locales

- Mantén credenciales, tokens, claves privadas, certificados con clave y configuraciones sensibles fuera del repositorio. Usa variables de entorno o un almacén de secretos en el entorno que corresponda.
- Revisa los archivos preparados antes de cada publicación. `.gitignore` se aplica a archivos sin seguimiento y requiere especial atención cuando un archivo sensible ya fue versionado.
- Si se publica un secreto por accidente, revócalo o rótalo y coordina la respuesta con el mantenedor.
- Mantén el certificado de desarrollo fuera de Git. [Configuración HTTPS](docs/SETUP.md#api)

## Superficie actual

- ASP.NET Core publica Swagger UI y OpenAPI únicamente en `Development`.
- `GET /WeatherForecast` es un endpoint público de ejemplo dentro del host que lo ejecuta. El proyecto todavía carece de autenticación de aplicación.
- Angular valida el host al servir el build con Express. Autoriza los nombres concretos exigidos por el entorno. [Ejecución del build con Express](docs/FRONTEND.md#ejecución-del-build-con-express)
