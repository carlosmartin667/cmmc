# SQL Server y Entity Framework Core

El contexto `CmmcDbContext` vive en `CMMC.Infrastructure/SqlServer`. Usa `Microsoft.EntityFrameworkCore.SqlServer` y mantiene `CMMC.Infrastructure` como ensamblado de migraciones. El modelo está vacío hasta que existan entidades solicitadas. El arranque de la API no crea ni migra automáticamente ninguna base.

## Instancia local

| Dato | Observación |
|---|---|
| Producto instalado | Microsoft SQL Server 2025, versión instalada `17.0.1155.3` según el registro |
| Edición e instancia | Enterprise Evaluation, instancia predeterminada `MSSQLSERVER` |
| Autenticación | Windows integrada, `LoginMode=1` |
| Conectividad | TCP deshabilitado. `1433` figura en la configuración `IPAll` sin un listener activo comprobado |
| Herramientas | SSMS y `sqlcmd` detectados |
| Estado de la prueba | El servicio estaba detenido y Windows rechazó iniciarlo con los permisos de la sesión. La disponibilidad de `cmmcDB` quedó pendiente |

Con la instancia iniciada, utiliza la autenticación integrada y el transporte local de memoria compartida. La siguiente operación se limita a `cmmcDB` y conserva la base si ya existe. La cuenta requiere el permiso de creación para una base nueva y acceso a los metadatos para verificarla.

```powershell
sqlcmd -S 'lpc:localhost' -E -d master -b -Q "IF DB_ID(N'cmmcDB') IS NULL CREATE DATABASE [cmmcDB]; SELECT name,state_desc,compatibility_level,collation_name FROM sys.databases WHERE name=N'cmmcDB';"
```

## Configuración de la API

Usa User Secrets con la clave `ConnectionStrings:CmmcDatabase` o la variable `ConnectionStrings__CmmcDatabase`. Una conexión integrada local puede usar `Server=lpc:localhost;Database=cmmcDB;Integrated Security=True;Encrypt=True`. Si la instancia de desarrollo presenta un certificado autofirmado, configura la confianza del certificado o aplica `TrustServerCertificate=True` únicamente a esa conexión local. Para autenticación SQL, obtén el secreto de un almacén autorizado.

Desde `backend/cmmcBackend`, comprueba la configuración de EF Core con `dotnet ef dbcontext info --project CMMC.Infrastructure --startup-project CMMC.API --context CmmcDbContext`. Ejecuta el perfil de desarrollo y compara [live](http://localhost:5268/health/live) con [ready](http://localhost:5268/health/ready). El readiness comprueba la conexión mediante EF Core con un límite de cuatro segundos. Un resultado `503` indica que la base no está disponible para la API.

## Migraciones

Desde `backend/cmmcBackend`, prepara migraciones cuando existan entidades aprobadas.

```powershell
dotnet tool restore
dotnet ef migrations add NombreDeCambio --project CMMC.Infrastructure --startup-project CMMC.API --output-dir SqlServer/Migrations
```

Revisa el SQL resultante antes de aplicar una migración. Ejecuta la aplicación de cambios únicamente contra la base y el entorno aprobados. [Migraciones de EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
