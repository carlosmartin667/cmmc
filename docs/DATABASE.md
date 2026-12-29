# Bases de datos y Entity Framework Core

Esta guía conserva la operación de SQL Server local. Para PostgreSQL consultá [Neon](NEON.md), [selección del proveedor](MULTI-DATABASE.md) y [migraciones por contexto](MIGRATIONS.md). Nunca copies datos de la instancia local a la nube sin autorización.

El contexto `CmmcDbContext` vive en `CMMC.Infrastructure/SqlServer`. Usa `Microsoft.EntityFrameworkCore.SqlServer` y mantiene `CMMC.Infrastructure` como ensamblado de migraciones. El modelo incluye Identity, autorización, sesiones y auditoría. Las migraciones se aplican por separado del arranque de la API. [Modelo SQL](DATABASE-MODEL.md)

## Instancia local verificada para la etapa 6

SQL Server reportó **Enterprise Developer Edition (64-bit)**, **17.0.1000.7**, instancia **MSSQLSERVER02** y `cmmcDB` **ONLINE** con compatibilidad **170**. La sesión local usó memoria compartida y autenticación integrada `NTLM`, con puerto TCP nulo. Se respaldó `cmmcDB` mediante `BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM` y se verificó con `RESTORE VERIFYONLY` antes de aplicar la migración. `/health/ready` respondió `200` por HTTPS tras la migración.

## Diagnóstico de la instancia anterior

| Dato | Observación |
|---|---|
| Producto de origen | Microsoft SQL Server 2025, versión base `17.0.1000.7` y nivel de parche `17.0.1155.3` |
| Edición e instancia de origen | Enterprise Evaluation, instancia predeterminada `MSSQLSERVER` |
| Autenticación | Windows integrada, `LoginMode=1` |
| Conectividad | TCP deshabilitado. `1433` figura en la configuración `IPAll` sin un listener activo comprobado |
| Herramientas | SSMS y `sqlcmd` detectados |
| Diagnóstico del arranque | El Visor de eventos confirmó el vencimiento de la evaluación. El servicio estaba detenido con inicio automático, error Win32 `1066` y error específico `17051` |

El 5 de diciembre de 2026 se verificó un respaldo en frío fuera de Git con 326 archivos cotejados mediante SHA-256, incluidos 33 archivos de datos y registros, y exportaciones del registro de Windows para el servicio y la instancia. Se verificó la firma Microsoft del medio Enterprise Developer y se abrió **Edition Upgrade** sobre la instancia predeterminada. La instalación nombrada `MSSQLSERVER01` ya existía al iniciar la recuperación y quedó fuera de la operación. [Rutas de actualización de SQL Server 2025](https://learn.microsoft.com/en-us/sql/database-engine/install-windows/supported-version-and-edition-upgrades-2025) · [Cambio de edición](https://learn.microsoft.com/en-us/sql/database-engine/install-windows/upgrade-to-a-different-edition-of-sql-server-setup)

Al comenzar la etapa 6, Windows registraba `MSSQLSERVER02` como la instancia activa y `cmmcDB` ya existía allí. La operación posterior utilizó esa instalación existente. La siguiente consulta verifica la base mediante autenticación integrada.

```powershell
sqlcmd -S 'lpc:localhost\MSSQLSERVER02' -E -C -d master -b -Q "SELECT name,state_desc,compatibility_level,collation_name FROM sys.databases WHERE name=N'cmmcDB';"
```

## Configuración de la API

El retiro del correo transaccional carece de cambios de esquema. Se conservan los campos estándar de Identity y el historial de auditoría. EF Core confirmó que el modelo coincide con la última migración. `DBCC CHECKDB` verificó la integridad de `cmmcDB` y la API devolvió `200` en readiness conectado a la base. Las pruebas de escritura se ejecutaron en bases desechables. [Modelo SQL](DATABASE-MODEL.md)

Usa User Secrets con la clave `ConnectionStrings:CmmcDatabase` o la variable `ConnectionStrings__CmmcDatabase`. La conexión local apunta a cmmcDB en MSSQLSERVER02 con autenticación integrada de Windows. Si el certificado local es autofirmado, configura su confianza o limita `TrustServerCertificate=True` a esa conexión de desarrollo.

Desde `backend/cmmcBackend`, comprueba la configuración de EF Core con `dotnet ef dbcontext info --project CMMC.Infrastructure --startup-project CMMC.API --context CmmcDbContext`. Ejecuta el perfil HTTPS y compara [live](https://localhost:7268/health/live) con [ready](https://localhost:7268/health/ready). Readiness comprueba la conexión por EF Core con un límite de cuatro segundos. Un resultado `503` indica que la base no está disponible para la API.

## Migraciones

Desde `backend/cmmcBackend`, prepara migraciones cuando existan entidades aprobadas.

```powershell
dotnet tool restore
dotnet ef migrations add NombreDeCambio --context CmmcDbContext --project CMMC.Infrastructure --startup-project CMMC.API --output-dir SqlServer/Migrations
```

Revisa el SQL resultante antes de aplicar una migración. Ejecuta la aplicación de cambios únicamente contra la base y el entorno aprobados. [Migraciones de EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
