# Estado y despliegue de CMMC

**Preparación de Development.** Sobre la revisión `2278fc3` se prepararon cambios locales. Se crearon [frontend](https://vercel.com/carlosmartin667s-projects/cmmc-frontend) y [backend](https://vercel.com/carlosmartin667s-projects/cmmc-backend) en Hobby y tres [proyectos Neon](https://console.neon.tech/app/org-rapid-leaf-45605744/projects) en Free. No hay URL de aplicación verificada. Las migraciones remotas están aplazadas por decisión del usuario.

| Ambiente | Rama prevista | Proyecto Neon | Base | Validación remota |
|---|---|---|---|---|
| Development | dev | cmmc-dev | cmmcDB_DEV | Pendiente |
| Homologación | homo | cmmc-homo | cmmcDB_HOMO | Pendiente |
| Production | main | cmmc-prod | cmmcDB | Pendiente |

## Primera entrega

1. Confirmar [elegibilidad y cuotas](COSTS.md). Revisar las diferencias y [las ramas](BRANCHING.md). Solicitar autorización específica para escribir en Git y GitHub.
2. Conservar desactivado el despliegue. Preparar la vinculación a GitHub con los despliegues nativos deshabilitados en ambos proyectos. Verificar que la conexión no publique el contenido previo de main. Configurar [variables y restricciones](ENVIRONMENTS.md) y comprobar la protección de Preview sin autenticar.
3. Una vez reanudadas las migraciones, revisar y aplicar el esquema de dev, habilitar el rol restringido y ejecutar la inicialización explícita. [Neon](NEON.md) · [Migraciones](MIGRATIONS.md)
4. Revisar el Quality Gate local para la revisión candidata. Incorporar el job de entrega solo con el ambiente listo y la autorización correspondiente. [CI/CD](CI-CD.md) compila y comprueba ambos proyectos en el runner. Si falla una verificación, detener la promoción y consultar [recuperación](ROLLBACK.md).
5. Verificar la URL inmutable y el alias. Comprobar live y ready en 200, Swagger cerrado y la ruta de ingreso visible. Abrir una ruta privada sin sesión y esperar el ingreso. Con una cuenta autorizada validar cambio obligatorio, sesión, recarga, renovación, permisos, auditoría y cierre. Repetir tras reinicio y comprobar que las otras bases y sesiones permanecen aisladas.
6. Registrar SHA, ID de migración, URLs, métricas y resultado de cada comprobación. Repetir en homo y finalmente en main, previa aprobación. Nunca usar cuentas de prueba en producción.

## Reproducir las validaciones locales

```powershell
Push-Location frontend/cmmcFrontend
npm ci
npm run typecheck
npm run lint
npm run test:coverage
npm run build
npm audit
Pop-Location
Push-Location backend/cmmcBackend
dotnet restore CMMC.slnx
dotnet build CMMC.slnx -c Release --no-restore -warnaserror
dotnet test CMMC.slnx -c Release --no-build
dotnet format CMMC.slnx --verify-no-changes --no-restore
dotnet package list --project CMMC.slnx --vulnerable --include-transitive
Pop-Location
```

El comando de .NET termina sin descubrir una suite versionada. Las pruebas complementarias de HTTP, PostgreSQL y del proxy se ejecutan fuera del repositorio. [Docker](DOCKER.md) · [SonarQube](SONARQUBE.md) · [Puesta en marcha local](SETUP.md)
