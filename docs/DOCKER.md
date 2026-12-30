# Contenedor Linux

Desde `backend/cmmcBackend` se puede repetir la comprobación de arranque. Usar un puerto local libre.

```powershell
docker build -t cmmc-local .
$id = docker run --rm -d -p 127.0.0.1:58080:8080 cmmc-local
try {
    Invoke-WebRequest http://127.0.0.1:58080/health/live -MaximumRetryCount 5 -RetryIntervalSec 2
    docker exec $id dotnet CMMC.API.dll --check-live
} finally {
    docker stop $id
}
```

El SDK 11 restaura y publica en Release. La etapa final contiene ASP.NET Core 11 y ejecuta Kestrel como usuario de aplicación. El contexto Docker limita las entradas al código, proyectos y configuración pública. El chequeo anterior solo valida el proceso. Para readiness se necesita conectividad y en PostgreSQL el esquema actualizado.

En Vercel declarar `PORT` también en el proyecto. Configurar los [secretos del ambiente](ENVIRONMENTS.md) al ejecutar. No pasar secretos como argumentos de compilación ni copiar archivos de claves. Comprobar rotación y revocación tras sustituir la instancia. La base conserva sesiones, claves protegidas, auditoría y contador de autenticación.


## Integración en una instancia desechable

Con la solución en Release y la herramienta EF restaurada, la [suite de sesiones](../backend/cmmcBackend/CMMC.Tests/ContainerSession.ps1) usa puertos de loopback aleatorios, una base PostgreSQL temporal y la imagen Linux de la API. Aplica dos veces el modelo, crea un rol restringido, comprueba diez cuentas y los cinco roles, fuerza la rotación de contraseña y valida TOTP, recuperación, revocación y auditoría. Al sustituir el contenedor usa los mismos certificados y conserva la base temporal hasta finalizar la prueba. [Comandos](DEPLOYMENT.md)
