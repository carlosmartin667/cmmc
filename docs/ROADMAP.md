# Estado técnico y siguientes pasos

| Área | Estado |
|---|---|
| Tabler y Angular | Layout integrado, preferencias de tema, rutas y pantalla de estado |
| API | Backend modular, endpoints de estado, health checks y Swagger en desarrollo |
| SQL Server | Enterprise Developer en `MSSQLSERVER02`. `cmmcDB` online, con respaldo SQL verificado y migración aplicada |
| Comunicación | HTTPS, orígenes CORS exactos, JWT Bearer y health checks independientes |
| Calidad | CI para frontend y backend. Ambos Quality Gates aprobaron con cobertura auxiliar local |
| Autenticación de CMMC | JWT, sesiones, TOTP, administración, permisos y auditoría. La entrega de correo depende de un relay SMTP autorizado |

Los cambios de dominio y el despliegue público requieren un alcance propio.
