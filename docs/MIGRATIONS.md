# Migraciones de EF Core 11

SQL Server conserva `20261206011148_IdentityAndSecurity`. PostgreSQL tiene `20261229165022_InitialPostgres`, con el DDL inicial generado por Npgsql dentro de la migración, snapshot y reversión independientes. EF controla historial y transacción. La API no migra al iniciar.

En cmmcDB_DEV se revisó y aplicó la migración inicial del contexto de PostgreSQL. El historial de EF tiene una fila. El rol de servicio solo puede consultar el historial. La validación posterior generó SQL de avance y reversión fuera del repositorio y comprobó que los dos modelos están al día. Las ejecuciones repetidas de CI apuntan a una base temporal.

## Para un cambio compartido

Modificar las entidades y sus configuraciones. Desde `backend/cmmcBackend` ejecutar con el manifiesto del repositorio. Elegir un nombre nuevo para cada modificación. Omitir los dos comandos add si solo se está validando el modelo.

```powershell
dotnet tool restore
$opciones = @('--project','CMMC.Infrastructure','--startup-project','CMMC.API')
dotnet ef migrations add CambioNegocioSql -c CmmcDbContext -o SqlServer/Migrations @opciones
dotnet ef migrations add CambioNegocioPg -c PostgresContext -o PostgreSql/Migrations @opciones
dotnet build CMMC.slnx -c Release
foreach ($contexto in 'CmmcDbContext','PostgresContext') {
    dotnet ef migrations has-pending-model-changes -c $contexto @opciones
    dotnet ef migrations script --idempotent -c $contexto @opciones -o "$env:TEMP/$contexto.sql"
}
```

Revisar ambos scripts, incluidas conversiones, índices, duración de bloqueos, valores preexistentes, cascadas y posible pérdida de datos. Probar dos ejecuciones y el comportamiento de la versión anterior. Priorizar agregar columnas compatibles, completar datos y retirar la estructura antigua en otra entrega. Pedir autorización y verificar la restauración antes de toda operación destructiva.

## Aplicación por ambiente

1. Revisar el script idempotente generado desde la revisión aprobada, comprobar su SHA-256 y registrar el resultado por ambiente. Esta etapa solo aplica SQL en un contenedor aislado y efímero de CI.
2. Para un proceso autorizado con `Deployment__Branch` y `ConnectionStrings__CmmcDatabaseDirect` cargados de forma segura, ejecutar `dotnet ef database update -c PostgresContext -p CMMC.Infrastructure -s CMMC.API --configuration Release --no-build`. La fábrica usa solo la conexión directa para PostgreSQL. Eliminar esas variables al terminar. En local, usar `-c CmmcDbContext` con User Secrets de la API solo si se aprobó actualizar SQL Server.
3. Comprobar `__EFMigrationsHistory`, permisos del rol de servicio, ready y operaciones de negocio. No ejecutar en paralelo con CI. Un fallo bloquea la entrega. Conservar la evidencia y seguir [recuperación](ROLLBACK.md).
4. Validar primero dev, después homo y por último main con aprobación. No aplicar DDL desde el editor de Neon ni usar EnsureDeleted.
