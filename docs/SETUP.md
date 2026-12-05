# Configuración local

| Herramienta | Versión usada |
|---|---|
| SDK .NET | 11.0.100, fijado en `global.json` con avance de parche |
| Node.js | 26.13.1 |
| npm | 12.2.3 |
| SQL Server | Instancia local existente, con autenticación integrada |
| Git | Git para Windows |

```powershell
git clone https://github.com/carlosmartin667/cmmc.git
Set-Location cmmc
dotnet tool restore
```

El manifiesto restaura `dotnet-ef` para el repositorio. Desde la raíz comprueba el SDK mediante `dotnet --version`. Angular 22 admite las versiones de Node.js y TypeScript declaradas. [Compatibilidad Angular](https://angular.dev/reference/versions)

## API

```powershell
Set-Location backend/cmmcBackend
dotnet restore CMMC.slnx
dotnet build CMMC.slnx --no-restore
dotnet run --project CMMC.API --no-build --launch-profile http
```

Configura la conexión local y comprueba `/health/ready` para validar SQL Server. [Base de datos](DATABASE.md)

Para HTTPS, detén el perfil HTTP, comprueba el certificado y usa `https`. Si falta el certificado de desarrollo, `dotnet dev-certs https --trust` lo crea o marca como confiable para el usuario local según el estado del equipo. [Certificados .NET](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-dev-certs)

```powershell
dotnet dev-certs https --check --trust
dotnet run --project CMMC.API --no-build --launch-profile https
```

## Frontend

```powershell
Set-Location frontend/cmmcFrontend
npm ci
npm start
```

Ejecuta el bloque desde la raíz en una segunda terminal. Abre [http://localhost:4200/estado](http://localhost:4200/estado). [Compilación, pruebas y Express](FRONTEND.md)
