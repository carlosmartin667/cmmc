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

## Análisis histórico de la revisión `983d164`

El análisis local de .NET para `983d164` importó cobertura HTTP con SQL Server aislado durante la etapa de correo transaccional. El proyecto retiró esa función el 9 de diciembre de 2026. El análisis histórico mantuvo todo el backend en su alcance habitual y conservó los umbrales de Sonar way.

| Métrica | Backend `983d164` |
|---|---:|
| Cobertura total | 47,5 % |
| Cobertura de código nuevo | 47,1 % |
| Umbral de cobertura de código nuevo | 80 % |
| Duplicación total y de código nuevo | 0,0 % |
| Bugs, vulnerabilidades, hotspots y code smells | 0 / 0 / 0 / 0 |
| Quality Gate | Rechazado por cobertura |

## Retiro del correo transaccional

Los análisis locales del 9 de diciembre de 2026 usaron el árbol de trabajo sin commit sobre `d9421a2`. SonarQube analizó 50 archivos de frontend y los cuatro proyectos .NET. El frontend importó el LCOV de las dos pruebas versionadas. El backend importó cobertura HTTP de autenticación, sesiones, segundo factor, usuarios, roles, jerarquía y auditoría con SQL Server aislado.

| Métrica | Frontend | Backend |
|---|---:|---:|
| Cobertura total | 1,5 % | 82,9 % |
| Cobertura de código nuevo | 0,0 % | 82,7 % |
| Duplicación de código nuevo | 0,0 % | 0,0 % |
| Bugs, vulnerabilidades, hotspots y code smells | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| Quality Gate Sonar way | Aprobado con la excepción existente para cambios pequeños | Aprobado |

SonarQube contó ocho líneas nuevas en el frontend, una de ellas sujeta a cobertura. La regla existente para cambios pequeños omitió las condiciones de duplicación y cobertura. Se conservaron los umbrales, perfiles y exclusiones. Los escáneres señalaron que algunos archivos locales carecían de atribución Git al analizar cambios sin commit. [Regla de SonarQube](https://docs.sonarsource.com/sonarqube-community-build/quality-standards-administration/managing-quality-gates/introduction-to-quality-gates)

## Proxy HTTPS local

El análisis del frontend del 9 de diciembre de 2026 usó los cambios locales sobre `d9421a2`. Importó la cobertura de las dos pruebas Angular versionadas y de pruebas HTTP y TLS auxiliares del proxy, ejecutadas fuera del repositorio. Se comprobó el reenvío, los preflights, el rechazo de tráfico HTTP y el rechazo de un certificado sin confianza.

| Métrica | Frontend |
|---|---:|
| Cobertura total | 9,5 % |
| Cobertura de código nuevo | 89,7 % |
| Duplicación de código nuevo | 0,0 % |
| Bugs, vulnerabilidades, hotspots y code smells | 0 / 0 / 0 / 0 |
| Quality Gate Sonar way | Aprobado con umbral de cobertura nueva del 80 % |

El cambio de proxy no modificó el código del backend. Su análisis local vigente conserva el Quality Gate aprobado y el 82,7 % de cobertura nueva. Los dos proyectos mantienen sus umbrales, perfiles y exclusiones. [Frontend](http://localhost:9000/dashboard?id=cmmc-frontend) · [Backend](http://localhost:9000/dashboard?id=cmmc-backend)

## Diagnóstico del HTTP 401 de inicio de sesión

El análisis local del frontend del 9 de diciembre de 2026, a las 17:43 de Buenos Aires, incluyó 52 archivos del árbol de trabajo sobre `d9421a2`, con cambios sin commit. Importó la cobertura de las dos pruebas versionadas, quince pruebas auxiliares de autenticación y dos escenarios auxiliares del proxy HTTPS. Las pruebas auxiliares se ejecutaron fuera del repositorio. El análisis vigente del backend corresponde al retiro del correo transaccional sobre la misma revisión. [Frontend](http://localhost:9000/dashboard?id=cmmc-frontend) · [Backend](http://localhost:9000/dashboard?id=cmmc-backend)

| Métrica | Frontend del diagnóstico | Backend vigente |
|---|---:|---:|
| Cobertura total | 19,7 % | 82,9 % |
| Cobertura de código nuevo | 93,1 % | 82,7 % |
| Duplicación de código nuevo | 0,0 % | 0,0 % |
| Bugs, vulnerabilidades, hotspots y code smells | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| Quality Gate Sonar way | Aprobado | Aprobado |

El umbral de cobertura nueva sigue en 80 %. El escáner del frontend reportó atribución Git incompleta en archivos con cambios locales.
