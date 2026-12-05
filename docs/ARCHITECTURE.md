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

`CMMC.API` registra `Application` e `Infrastructure` mediante inyección de dependencias. `Infrastructure` implementa el contrato de `Application`, y `Application` depende de `Domain`. El contexto de persistencia todavía tiene un modelo vacío, porque el alcance actual termina en la observación de infraestructura.

[Frontend](FRONTEND.md) · [Backend](BACKEND.md) · [SQL Server](DATABASE.md)
