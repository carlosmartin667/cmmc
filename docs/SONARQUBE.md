# SonarQube

Servidor local verificado **26.9.0.129388**, edición Community Build. El MCP **1.26.0.4269** del equipo se usa para consultar proyectos, medidas, hallazgos y puertas. Los perfiles C#, TypeScript, JavaScript, CSS y HTML y el Quality Gate predeterminado son **Sonar way**.

| Proyecto | Fuentes | Escáner |
|---|---|---|
| [cmmc-frontend](http://localhost:9000/dashboard?id=cmmc-frontend) | TypeScript, plantillas y Sass bajo `frontend/cmmcFrontend/src` | SonarScanner CLI **8.5.0.16571** |
| [cmmc-backend](http://localhost:9000/dashboard?id=cmmc-backend) | C# de los proyectos de `backend/cmmcBackend` | SonarScanner para .NET **11.3.0** |

Los análisis excluyen salidas, cachés, dependencias y la copia upstream de Tabler. La cobertura Angular se importa desde el LCOV de Vitest. No hay suites .NET en la solución actual. La edición local permite dos proyectos independientes para separar perfiles, cobertura y métricas de lenguajes distintos.

## Análisis local

Usa un token autorizado desde el almacén de secretos del entorno. Las variables `SONAR_HOST_URL` y `SONAR_TOKEN` se deben establecer solo en la sesión que los necesita.

En `frontend/cmmcFrontend`, ejecuta `npm run test:coverage` seguido de `sonar-scanner`. El archivo `sonar-project.properties` define el proyecto y el LCOV. [SonarScanner CLI](https://docs.sonarsource.com/sonarqube-server/analyzing-source-code/scanners/sonarscanner)

En `backend/cmmcBackend`, ejecuta las tres fases de SonarScanner para .NET con la solución CMMC.

```powershell
dotnet sonarscanner begin /k:cmmc-backend "/d:sonar.host.url=$env:SONAR_HOST_URL" "/d:sonar.token=$env:SONAR_TOKEN" /d:sonar.scanner.scanAll=false /d:sonar.qualitygate.wait=true
dotnet build CMMC.slnx -c Release --no-incremental
dotnet sonarscanner end "/d:sonar.token=$env:SONAR_TOKEN"
```

La revisión de referencia es `400cf45b88b987152b147b66cd1c4028eb264ad4`. Los proyectos de SonarQube conservan la actividad de los análisis. [CI y conectividad](CI-CD.md)

## Resultados de la segunda etapa

El análisis final de frontend corresponde a `dab8992` y el de backend a `2598fe2`. Los cambios posteriores de documentación no modifican las fuentes analizadas.

| Métrica | Frontend inicial | Frontend final | Backend inicial | Backend final |
|---|---:|---:|---:|---:|
| Bugs | 0 | 0 | 0 | 0 |
| Vulnerabilidades | 0 | 0 | 0 | 0 |
| Security Hotspots | 0 | 0 | 0 | 0 |
| Code Smells | 2 | 0 | 1 | 0 |
| Duplicación total | 0 % | 0 % | 0 % | 0 % |
| Duplicación de código nuevo | Sin valor | 0 % | Sin valor | 0 % |
| Cobertura de SonarQube | 37,5 % | 5,0 % | 0,0 % | 0,0 % |
| Complejidad ciclomática | 12 | 92 | 10 | 20 |
| Complejidad cognitiva | 4 | 32 | 2 | 11 |
| Mantenibilidad, fiabilidad y seguridad | A / A / A | A / A / A | A / A / A | A / A / A |
| Quality Gate | Passed | Failed | Passed | Failed |

En los dos análisis finales, la cobertura de código nuevo fue **0,0 %** frente al umbral de **80 %**. Los dos Gates registraron **0 % de duplicación** y **0 hallazgos nuevos**. SonarQube no registró hotspots que requirieran revisión. Las suites quedaron intactas y la medida de cobertura de SonarQube corresponde a todo el código analizado, incluidos archivos que las dos pruebas existentes de Angular no ejecutan.

## Validación local de la revisión b8a8885

| Métrica | Frontend | Backend |
|---|---:|---:|
| Cobertura total de SonarQube | 86,5 % | 95,5 % |
| Cobertura de código nuevo | 90,4 % | 94,3 % |
| Duplicación total y de código nuevo | 0 % | 0 % |
| Bugs, vulnerabilidades, hotspots y code smells | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| Mantenibilidad, fiabilidad y seguridad | A / A / A | A / A / A |
| Quality Gate Sonar way | Aprobado | Aprobado |

Angular importó el LCOV de 11 pruebas, incluidas las dos versionadas y nueve auxiliares. .NET importó la cobertura de solicitudes HTTP instrumentadas con `dotnet-coverage` en desarrollo y producción. La captura de .NET se realizó durante la recuperación de SQL Server, por lo que ejercitó el modo sin conexión. Se mantuvieron los umbrales y las suites de GitHub Actions. [Validaciones de CI](CI-CD.md)

## Resultados de la etapa 6

| Métrica | Frontend `6e86b5c` | Backend `4bdab5d` |
|---|---:|---:|
| Cobertura total | 84,2 % | 90,4 % |
| Cobertura de código nuevo | 86,2 % | 90,4 % |
| Duplicación de código nuevo | 0,0 % | 0,0 % |
| Bugs, vulnerabilidades, hotspots y code smells | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| Mantenibilidad, fiabilidad y seguridad | A / A / A | A / A / A |
| Quality Gate | Aprobado | Aprobado |

Angular importó cobertura de 30 pruebas, incluidas las dos versionadas. El backend importó solicitudes HTTP contra SQL aislado, la ejecución idempotente del bootstrap y la generación de SQL de avance y reversión. El script de avance coincidió con el SQL aplicado en `cmmcDB`. El SQL de reversión se generó para revisión. Se mantuvieron los umbrales, las suites versionadas y el alcance de código productivo. CI usa sus suites versionadas, por lo que sus métricas de cobertura pueden diferir. [CI](CI-CD.md)

## Validación del correo transaccional

El análisis local de .NET para `983d164` importó la cobertura de la prueba HTTP con SQL Server aislado y un relay STARTTLS local. Los escenarios ejercitaron las cinco plantillas, confirmación, restablecimiento, rechazo al reutilizar el token de recuperación, respuestas transitorias y permanentes y auditoría. La captura de esta revisión se centró en los flujos de correo. El análisis mantuvo todo el backend en su alcance habitual y conservó los umbrales de Sonar way.

| Métrica | Backend `983d164` |
|---|---:|
| Cobertura total | 47,5 % |
| Cobertura de código nuevo | 47,1 % |
| Umbral de cobertura de código nuevo | 80 % |
| Duplicación total y de código nuevo | 0,0 % |
| Bugs, vulnerabilidades, hotspots y code smells | 0 / 0 / 0 / 0 |
| Quality Gate | Rechazado por cobertura |

La verificación con Gmail alcanzó la negociación STARTTLS y la validación del certificado de `smtp.gmail.com:587`. La autenticación y la recepción en el buzón están pendientes de la configuración local de la cuenta autorizada. [SonarQube local](http://localhost:9000/dashboard?id=cmmc-backend) · [Configuración de Gmail](AUTHENTICATION.md#correo-transaccional)
