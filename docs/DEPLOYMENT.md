# Estado y despliegue de CMMC

El esquema y las diez cuentas están en Neon Development. En la revisión `4236eed` se verificaron la carga de Angular, Kestrel sobre HTTPS, Swagger y la disponibilidad de PostgreSQL en Preview. Quedan pendientes el alias del frontend, el acceso desde Angular a las rutas anidadas de la API y la validación de las diez cuentas desde Internet. [CI/CD](CI-CD.md) · [Vercel](VERCEL.md)

La [API de dev](https://cmmc-backend-dev-rddthoh2.vercel.app/health/ready), [Swagger](https://cmmc-backend-dev-rddthoh2.vercel.app/swagger/index.html) y [OpenAPI](https://cmmc-backend-dev-rddthoh2.vercel.app/openapi/v1.json) requieren acceso a Preview. El usuario de Windows puede recuperar cada clave inicial mediante [el script de credenciales](USERS.md).

| Ambiente | Rama prevista | Proyecto Neon | Base | Validación remota |
|---|---|---|---|---|
| Development | dev | cmmc-dev | cmmcDB_DEV | EF aplicado, 10 cuentas, API local conectada |
| Homologación | homo | cmmc-homo | cmmcDB_HOMO | Bloqueado |
| Production | main | cmmc-prod | cmmcDB | Bloqueado |

## Primera entrega de Development

1. Revisar cambios, cuota gratuita y [reglas de publicación](../AGENTS.md). Obtener la autorización para la revisión de dev y las variables de Development.
2. Verificar [secretos, orígenes y alias](ENVIRONMENTS.md). Mantener desactivados los despliegues nativos por Git. El runner usa la integración Git de los dos proyectos para compilar el mismo SHA.
3. Registrar los dos análisis de [SonarQube](SONARQUBE.md) para el SHA candidato y aplicar [CI/CD](CI-CD.md). El esquema de [Neon](NEON.md) ya está creado. Los trabajos de entrega consumen el esquema existente.
4. Comprobar desde Internet la protección de Preview, TLS, live, ready, Swagger, OpenAPI, carga directa de rutas privadas y respuesta 401 a una petición anónima desde el proxy. Registrar las URL verificadas y los identificadores de entrega.
5. Usar las [diez cuentas](USERS.md) desde el navegador. Verificar el cambio obligatorio, recarga, renovación, cierre, TOTP y recuperación, acceso permitido y denegado según jerarquía, auditoría individual y persistencia tras desplegar de nuevo. Respetar el límite de autenticación y cerrar todas las sesiones de prueba.
6. Registrar SHA y resultado. Ante un fallo, detener la entrega y seguir [recuperación](ROLLBACK.md). Una promoción a otra rama requiere consentimiento específico.


## Reproducir las validaciones locales

```powershell
Push-Location frontend/cmmcFrontend
npm ci
npm run typecheck
npm run lint
npm run test:coverage
node --experimental-test-module-mocks --test tests/proxy.test.mjs tests/server.test.mjs
npm run build
npm audit
Pop-Location
Push-Location backend/cmmcBackend
dotnet restore CMMC.slnx
dotnet build CMMC.slnx -c Release --no-restore -warnaserror
dotnet test CMMC.slnx -c Release --no-build --collect:"XPlat Code Coverage"
dotnet format CMMC.slnx --verify-no-changes --no-restore
dotnet package list --project CMMC.slnx --vulnerable --include-transitive
dotnet tool restore
docker build --tag cmmc-ci .
pwsh -NoProfile -File ./CMMC.Tests/ContainerSession.ps1 -Image cmmc-ci
Pop-Location
```

La solución incluye CMMC.Tests. Desde el directorio del backend, con Docker en modo Linux, ejecutar la suite de integración en un proceso PowerShell separado. [Contenedores](DOCKER.md) · [SonarQube](SONARQUBE.md)
