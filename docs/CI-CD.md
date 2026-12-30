# Integración continua

El flujo local [CMMC](../.github/workflows/cmmc.yml) llama a Frontend CI y Backend CI en pushes y PR hacia dev, homo y main. Los jobs usan permisos de lectura, checkout sin persistencia y tiempos máximos. Los PR ejecutan validaciones sin secretos de despliegue. Los workflows reutilizables conservan su ejecución manual de validación.

El backend verifica los dos modelos, genera scripts idempotentes, aplica dos veces el de PostgreSQL en un contenedor aislado y prueba la imagen Linux. El frontend verifica también la función de proxy y el índice CSR. Las auditorías de dependencias bloquean la entrega si detectan vulnerabilidades.

## Control de entrega

El push autorizado exige los tres jobs de validación y la política de rama del Environment. `CMMC_DEPLOY_ENABLED=false` bloquea la publicación. Cuando vale `true`, el SHA exacto revisado debe coincidir con `CMMC_SONAR_SHA`. La variable es una acreditación del operador local, por lo que requiere autorización y dos análisis aprobados por revisión. El runner alojado carece de conectividad al SonarQube local. Un valor ausente o distinto bloquea la entrega. [SonarQube](SONARQUBE.md)

El [script de entrega](../scripts/deploy-vercel.mjs) pide a Vercel la compilación de la rama y SHA revisados, espera READY y verifica que proyecto, revisión y destino coincidan. Comprueba la API y las rutas de Angular antes de actualizar los alias. La función de proxy debe devolver 401 sin sesión. El trabajo solo lee el repositorio y utiliza secretos del ambiente seleccionado. Las pruebas de esquema se limitan a PostgreSQL efímero.

La [ejecución publicada en dev](https://github.com/carlosmartin667/cmmc/actions/runs/52659181313) para `635ad84` pasó promotion, backend, frontend y comprobación de bloqueo. La validación local actual incluye pruebas Angular, Express, proxy HTTPS, xUnit y sesiones contra Docker. Se debe comprobar una ejecución remota del flujo actualizado tras autorizar el push.

Los tres ambientes están bloqueados en GitHub. Para esta entrega se habilita únicamente Development una vez disponibles las credenciales y la evidencia del SHA. Homologación y Producción requieren autorización independiente. [Variables](ENVIRONMENTS.md) · [Ramas](BRANCHING.md)

| Workflow | Validaciones |
|---|---|
| frontend-ci.yml | TypeScript, ESLint, Vitest, Node, build, proxy y npm audit |
| backend-ci.yml | .NET Release, formato, pruebas, cobertura, auditoría NuGet, EF y contenedores temporales |
| cmmc.yml | Origen de PR, dependencias de CI, ambiente, revisión SonarQube y entrega condicional |

Las ejecuciones manuales de análisis desde main requieren un servidor HTTPS autorizado, variables y secretos independientes de análisis. Puesto que el repositorio es público, limitar los secretos al job de entrega posterior al push.
