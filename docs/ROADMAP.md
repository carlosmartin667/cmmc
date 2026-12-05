# Estado técnico y siguientes pasos

| Área | Estado |
|---|---|
| Tabler y Angular | Layout integrado, preferencias de tema, rutas y pantalla de estado |
| API | Backend modular, endpoints de estado, health checks y Swagger en desarrollo |
| SQL Server | Proveedor y contexto listos. Creación y verificación positiva de `cmmcDB` sujetas al inicio del servicio local |
| Comunicación | Proxy Angular, orígenes exactos y consumo del endpoint real con estados degradados |
| Calidad | CI para frontend y backend. Los Gates de SonarQube quedan pendientes por cobertura de código nuevo |
| Autenticación de CMMC | Excluida de esta etapa |

El primer trabajo pendiente de infraestructura es verificar `cmmcDB` con el servicio Windows activo. Los cambios de dominio, autenticación y despliegue requieren un alcance propio.
