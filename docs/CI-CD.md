# Integración continua

GitHub Actions ejecuta `Frontend CI` y `Backend CI` con un push a `main`, en pull requests hacia `main` y mediante ejecución manual. Las acciones se fijan a commits verificados. Los jobs alojados tienen acceso de lectura al código, trabajan con credenciales de checkout no persistentes y tienen tiempo límite.

La validación habitual se realiza localmente. Cualquier escritura en Git o GitHub y cualquier disparo manual de workflows requieren autorización expresa para la tarea. [Reglas de Git y GitHub](../AGENTS.md#git-y-github)

La validación del retiro de correo fue local. Incluyó compilación, formato .NET, tipos y lint de Angular, dos pruebas versionadas de Angular, pruebas HTTP contra SQL Server aislado, navegación con Browser y los dos análisis de SonarQube. [Resultados](SONARQUBE.md#retiro-del-correo-transaccional)

| Workflow | Validaciones |
|---|---|
| `frontend-ci.yml` | Node.js, caché npm, `npm ci`, TypeScript, ESLint, pruebas con LCOV, build de producción y `npm audit` |
| `backend-ci.yml` | SDK de `global.json`, restauración NuGet, build Release con analizadores, comando de pruebas de la solución, formato y auditoría transitiva |

La integración de SonarQube se ejecuta desde el equipo de desarrollo mientras el servicio esté en `localhost:9000`. Un runner alojado de GitHub tiene su propio localhost. La validación de CI está disponible de forma independiente. [Procedimiento local](SONARQUBE.md)

La cobertura auxiliar obtenida durante la recuperación de SQL Server y la etapa 6 corresponde a análisis locales. Frontend CI usa las dos pruebas Angular versionadas y Backend CI ejecuta el comando de pruebas de la solución actual. Los escenarios auxiliares de autenticación, permisos y auditoría usaron una base SQL aislada. Reproducir la cobertura local requiere una captura equivalente de Angular y solicitudes HTTP instrumentadas de .NET. [Resultados de SonarQube](SONARQUBE.md)

En la revisión histórica `983d164`, los dos workflows finalizaron correctamente. [Backend CI](https://github.com/carlosmartin667/cmmc/actions/runs/47675398706) · [Frontend CI](https://github.com/carlosmartin667/cmmc/actions/runs/47675398718)

Para una futura conexión autorizada mediante HTTPS, configura `SONAR_ANALYSIS_ENABLED=true`, `SONAR_HOST_URL` y un secreto de análisis independiente para cada workflow, `SONAR_FRONTEND_TOKEN` y `SONAR_BACKEND_TOKEN`. La ejecución manual desde `main` debe habilitar la entrada `sonar`. Los eventos de pull request quedan en el camino de validación sin secretos.

Un runner propio puede acceder al servidor local desde una máquina autorizada. Este repositorio público requeriría aislar ese runner y excluir código de pull requests sin confianza del runner propio. Los workflows actuales usan runners alojados y cubren solo integración continua.
