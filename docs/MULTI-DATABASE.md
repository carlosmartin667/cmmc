# Selección del motor

`Database:Provider` admite `SqlServer` y `PostgreSql`. Sin configuración se utiliza SQL Server local. Una rama de despliegue o la marca de Vercel impiden ese valor predeterminado. Una configuración desconocida detiene el arranque. Las pruebas aisladas admiten loopback fuera de Vercel.

`CmmcDbContext` contiene el modelo compartido de Identity. `PostgresContext` lo extiende para separar snapshots y migraciones y almacenar las claves de protección y el contador compartido. La inyección resuelve la misma instancia por solicitud. Application y Domain conservan sus contratos sin dependencias de Npgsql.

| Tema | Decisión |
|---|---|
| Claves | Guid se mapea a uniqueidentifier o uuid. Los enteros generados usan la identidad de cada motor. |
| Tiempo | PostgreSQL usa timestamp with time zone. Los filtros de auditoría convierten los límites a UTC. SQL Server conserva DateTimeOffset. |
| Cadenas y booleanos | EF elige tipos Unicode o texto y bit o boolean. Se mantienen longitudes y restricciones. Los detalles serializados permanecen como texto. |
| Unicidad | Identity normaliza usuario, rol y correo. El correo tiene índice único filtrado con delimitadores de cada proveedor. No asumir la misma collation en búsquedas de texto libre. |
| Integridad | Se conservan concurrencia de Identity, relaciones, niveles y restricciones de borrado. El modelo actual no requiere convertir rowversion ni columnas decimales. |
| Escrituras de seguridad | SQL Server usa sp_getapplock y PostgreSQL usa pg_advisory_xact_lock con límite de espera. El bloqueo termina con la transacción y funciona con conexiones agrupadas. |
| Límites | PostgreSQL incrementa AuthWindow de forma atómica usando su reloj. La limpieza de ventanas vencidas no toca la auditoría. |

No hay sincronización entre proveedores. [Migraciones múltiples de EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/providers) · [Npgsql para Neon](https://neon.com/docs/guides/dotnet-entity-framework)
