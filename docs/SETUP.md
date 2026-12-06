# Configuración local

| Herramienta | Versión usada |
|---|---|
| SDK .NET | 11.0.100, fijado en `global.json` con avance de parche |
| Node.js | 26.13.1 |
| npm | 12.2.3 |
| SQL Server | SQL Server 2025 Enterprise Developer, instancia local `MSSQLSERVER02` y autenticación integrada |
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
dotnet run --project CMMC.API --no-build --launch-profile https
```

Configura la conexión local y comprueba `/health/ready` para validar SQL Server. Prepara la firma JWT y la inicialización explícita antes de ingresar. [Base de datos](DATABASE.md) · [Autenticación](AUTHENTICATION.md)

El perfil HTTPS requiere un certificado de desarrollo confiable. La API busca el certificado de firma JWT por `Security:Jwt:CertificateThumbprint` en el almacén personal del usuario. Usá un certificado de firma RSA separado del certificado HTTPS. [Certificados .NET](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-dev-certs)

```powershell
dotnet dev-certs https --check --trust
```

## Frontend

```powershell
Set-Location frontend/cmmcFrontend
npm ci
npm start -- --ssl --ssl-cert "$env:USERPROFILE/CMMC-local/tls/localhost.pem" --ssl-key "$env:USERPROFILE/CMMC-local/tls/localhost.key"
```

Ejecuta el bloque desde la raíz en una segunda terminal. El entorno preparado usa un certificado local ya confiable exportado a la carpeta privada `CMMC-local/tls`. Abre [Ingresar a CMMC](https://localhost:4200/ingresar). [Compilación, pruebas y Express](FRONTEND.md)
