# Arquitectura

En local, Angular o Express envía las solicitudes de `/api` a Kestrel por HTTPS. En Vercel, los recursos estáticos y la función de proxy residen en un proyecto, y ASP.NET Core en un contenedor separado. La función conserva el origen y limita los encabezados. La API valida el proxy, la identidad, la sesión, los permisos y el alcance antes de acceder a los datos. [Seguridad](SECURITY.md)

La API usa EF Core para acceder a SQL Server o a PostgreSQL. Cada despliegue usa un solo proveedor. [Persistencia por motor](MULTI-DATABASE.md)

| Área | Ubicación | Responsabilidad |
|---|---|---|
| Angular | `frontend/cmmcFrontend/src/` | Arranque, rutas, interfaz, servicios y configuración de frontend |
| Express | `frontend/cmmcFrontend/src/server.ts` | Servir el build de Angular y renderizar rutas no prerenderizadas |
| API | `backend/cmmcBackend/CMMC.API/` | HTTP, CORS, Problem Details, health checks y documentación OpenAPI |
| Application | `backend/cmmcBackend/CMMC.Application/` | Caso de uso de estado y contrato de conectividad |
| Domain | `backend/cmmcBackend/CMMC.Domain/` | Estados de disponibilidad y regla para el estado general |
| Infrastructure | `backend/cmmcBackend/CMMC.Infrastructure/` | Contextos EF Core, migraciones por motor, Identity y auditoría |
| Pruebas | `backend/cmmcBackend/CMMC.Tests/` | Configuración de Preview y seguridad de sesiones contra PostgreSQL temporal |
| Tabler upstream | `frontend/template/tabler/` | Fuentes, documentación, activos de referencia y licencias upstream |

`CMMC.API` registra `Application` e `Infrastructure` mediante inyección de dependencias. `Infrastructure` implementa la persistencia de Identity, seguridad y auditoría. Application contiene contratos y modelos de operación, y Domain contiene el catálogo de permisos. [Modelo SQL](DATABASE-MODEL.md)

El restablecimiento de contraseñas se resuelve en la administración de usuarios mediante Identity, dentro de la misma transacción que la revocación y la auditoría. Los proveedores de tokens registrados se destinan al restablecimiento interno y a TOTP. [Autenticación](AUTHENTICATION.md)

El arranque y el liveness de la API son independientes de SQL Server. El readiness comprueba la conexión por medio de Infrastructure y la pantalla de estado muestra el resultado de forma separada.

[Frontend](FRONTEND.md) · [Backend](BACKEND.md) · [SQL Server](DATABASE.md)
