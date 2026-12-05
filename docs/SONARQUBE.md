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
