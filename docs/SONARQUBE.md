# SonarQube

## Revisión de Development `4236eed`

Ambos Quality Gates locales aprobaron el SHA `4236eed9510443901db44fcf07edb09d7cddfd63`. Los dos análisis informaron cero errores, vulnerabilidades, puntos de seguridad pendientes y problemas de mantenibilidad. GitHub Actions ejecutó las validaciones del [push](https://github.com/carlosmartin667/cmmc/actions/runs/52908667857) por separado.

| Proyecto | Cobertura global | Líneas | Ramas | Cobertura de código nuevo |
|---|---:|---:|---:|---:|
| Frontend | 98,1 % | 98,7 % | 97,4 % | 99,0 % |
| Backend | 96,3 % | 96,3 % | Sin medición global | 96,3 % |

El informe del backend combina cuatro capturas XML de dotnet-coverage. A las pruebas de la revisión se sumaron pruebas auxiliares con Kestrel y PostgreSQL efímero para diez cuentas, inicialización de seguridad, rechazo de configuraciones inválidas, actividad de sesión y revocación individual. Al detener la base efímera, `/health/ready` respondió 503 y `/health/live` respondió 200. Estas capturas solo miden líneas. Falta medir el objetivo del 95 % de ramas en todo el backend.

## Development sobre 635ad84 con cambios locales

Los dos proyectos aprobaron el Quality Gate Sonar way en localhost. El análisis corresponde al árbol local con pruebas versionadas nuevas. Conserva reglas, umbrales y fuentes productivas. Los archivos sin commit carecen de atribución SCM hasta que se publique la revisión.

| Proyecto | Líneas | Ramas | Cobertura combinada | Bugs, vulnerabilidades y hotspots |
|---|---:|---:|---:|---|
| Angular y proxy | 98,7 % | 97,0 % | 98,0 % | 0 / 0 / 0 |
| .NET | 95,0 % | Sin medición global | 95,0 % | 0 / 0 / 0 |

El análisis frontend combina los LCOV de Angular y Node. El de backend combina informes XML de dotnet-coverage de pruebas .NET, procesos de inicialización, conexiones locales de SQL Server, API con PostgreSQL aislado y generación de SQL de EF en ambos sentidos. La generación de SQL de reversión solo escribe scripts fuera del repositorio. La cobertura de ramas del informe aislado de Coverlet abarca solo la suite unitaria. Sigue pendiente una medición completa de ramas .NET que incorpore las pruebas HTTP. La CI por sí sola no reproduce la cobertura combinada.


## Histórico de preparación de Vercel y PostgreSQL

Se analizaron los archivos locales sobre `2278fc3` con el Quality Gate existente. El código nuevo corresponde a la referencia configurada en cada proyecto y puede incluir trabajo anterior. El análisis no representa una ejecución de GitHub Actions.

| Proyecto | Gate | Cobertura nueva | Líneas nuevas cubiertas | Ramas nuevas cubiertas | Cobertura global |
|---|---|---|---|---|---|
| cmmc-frontend | Aprobado | 97,0 % | 97,6 % | 96,1 % | 26,9 % |
| cmmc-backend | Aprobado | 96,1 % | 96,1 % | Sin métrica | 96,2 % |

Ambos informes registraron cero bugs, vulnerabilidades, hallazgos nuevos y hotspots, con duplicación del 0 %. La importación de cobertura XML de .NET no informó cobertura de ramas, por lo que el objetivo de ramas del backend sigue sin verificar.

En la revisión anterior, el frontend incorporó LCOV de las dos pruebas versionadas y de escenarios auxiliares de ingreso y proxy. Se ejecutaron nueve pruebas Angular en una copia temporal, incluidas las dos existentes, y nueve de Node con el transporte HTTPS simulado. El backend combina capturas de dotnet-coverage de procesos reales de EF, inicialización, HTTP sobre PostgreSQL temporal con rol restringido, validaciones de configuración y endpoints locales de SQL Server. No se modificaron suites ni umbrales. Los archivos auxiliares son temporales y la CI por sí sola no reproduce estos porcentajes.

## Servidor y proyectos

Servidor local verificado **26.9.0.129388**, edición Community Build. El MCP **1.26.0.4269** del equipo se usa para consultar proyectos, medidas, hallazgos y puertas. Los perfiles C#, TypeScript, JavaScript, CSS y HTML y el Quality Gate predeterminado son **Sonar way**.

| Proyecto | Fuentes | Escáner |
|---|---|---|
| [cmmc-frontend](http://localhost:9000/dashboard?id=cmmc-frontend) | TypeScript, plantillas y Sass en `src` y proxy JavaScript en `api` | SonarScanner CLI **8.5.0.16571** |
| [cmmc-backend](http://localhost:9000/dashboard?id=cmmc-backend) | C# de los proyectos de `backend/cmmcBackend` | SonarScanner para .NET **11.3.0** |

Los análisis excluyen salidas, cachés, dependencias y la copia upstream de Tabler. La cobertura Angular se importa desde el LCOV de Vitest. La solución incluye el proyecto de pruebas CMMC.Tests. La edición local permite dos proyectos independientes para separar perfiles, cobertura y métricas de lenguajes distintos.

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
