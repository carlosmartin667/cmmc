# Arquitectura

El frontend, la API y SQL Server se ejecutan como procesos independientes. El frontend consulta la API local y muestra el resultado de las comprobaciones. La API accede a SQL Server por medio de EF Core.

| Área | Ubicación | Responsabilidad |
|---|---|---|
| Angular | `frontend/cmmcFrontend/src/` | Arranque, rutas, interfaz, servicios y configuración de frontend |
| Express | `frontend/cmmcFrontend/src/server.ts` | Servir el build de Angular y renderizar rutas no prerenderizadas |
| API | `backend/cmmcBackend/CMMC.API/` | HTTP, CORS, Problem Details, health checks y documentación OpenAPI |
| Application | `backend/cmmcBackend/CMMC.Application/` | Caso de uso de estado y contrato de conectividad |
| Domain | `backend/cmmcBackend/CMMC.Domain/` | Estados de disponibilidad y regla para el estado general |
| Infrastructure | `backend/cmmcBackend/CMMC.Infrastructure/` | Proveedor SQL Server, contexto EF Core y comprobación de conectividad |
| Tabler upstream | `frontend/template/tabler/` | Fuentes, documentación, activos de referencia y licencias upstream |

`CMMC.API` registra `Application` e `Infrastructure` mediante inyección de dependencias. `Infrastructure` implementa la persistencia de Identity, seguridad y auditoría. Application contiene contratos y modelos de operación, y Domain contiene el catálogo de permisos. [Modelo SQL](DATABASE-MODEL.md)

El restablecimiento de contraseñas se resuelve en la administración de usuarios mediante Identity, dentro de la misma transacción que la revocación y la auditoría. Los proveedores de tokens registrados se destinan al restablecimiento interno y a TOTP. [Autenticación](AUTHENTICATION.md)

El arranque y el liveness de la API son independientes de SQL Server. El readiness comprueba la conexión por medio de Infrastructure y la pantalla de estado muestra el resultado de forma separada.

[Frontend](FRONTEND.md) · [Backend](BACKEND.md) · [SQL Server](DATABASE.md)
