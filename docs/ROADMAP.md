# Estado técnico y siguientes pasos

| Área | Estado |
|---|---|
| Tabler y Angular | Layout integrado, preferencias de tema, rutas y pantalla de estado |
| API | Backend modular, endpoints de estado, health checks y Swagger en desarrollo |
| SQL Server | Enterprise Developer en `MSSQLSERVER02`. `cmmcDB` online, con respaldo SQL verificado y migración aplicada |
| Comunicación | HTTPS, orígenes CORS exactos, JWT Bearer y health checks independientes |
| Calidad | CI para frontend y backend. Ambos Quality Gates aprobaron la revisión local. Ver cobertura global y alcance en [SonarQube](SONARQUBE.md) |
| Autenticación de CMMC | JWT, sesiones, TOTP, administración, permisos y auditoría. El restablecimiento de contraseña es administrativo |

Falta validar las dos aplicaciones de Vercel desde Internet y comprobar cada cuenta en el navegador. [Seguimiento](DEPLOYMENT.md)
