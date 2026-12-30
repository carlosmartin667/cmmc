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

La configuración, compilación y validación se realizan localmente. El mantenedor autoriza por separado las escrituras en Git y GitHub. [Reglas del proyecto](../AGENTS.md#git-y-github)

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
dotnet dev-certs https --check
dotnet dev-certs https --check --trust
```

## Frontend

```powershell
Set-Location frontend/cmmcFrontend
npm ci
npm start
```

Ejecuta el bloque desde la raíz en una segunda terminal. El iniciador usa `%USERPROFILE%\CMMC-local\tls\localhost.pem` y `localhost.key`. Podés indicar otras rutas con `CMMC_TLS_CERT` y `CMMC_TLS_KEY`. Si la API presenta un certificado diferente, configura `CMMC_API_CA` con el PEM público que lo valida. Esa confianza adicional se limita a los procesos Node de CMMC.

Abre [Angular HTTPS](https://localhost:4200/ingresar). El puerto 4200 sirve TLS. Una URL anterior que empiece con `http://` debe abrirse con `https://`. Para iniciar Express desde el mismo directorio, ejecuta `npm run build` y `npm run serve:ssr:cmmcFrontend` y usa [Express HTTPS](https://localhost:4000/ingresar). Ambos frontends envían `/api` a [API HTTPS](https://localhost:7268/health/ready). [Frontend](FRONTEND.md)


## Validación de Development

El acceso remoto de la API se limita a la conexión de Neon de dev mediante variables de Preview. SQL Server sigue siendo el proveedor de inicio local. [Regresión y contenedores](DEPLOYMENT.md) · [Credenciales temporales de Windows](USERS.md) · [Acceso a Vercel](ENVIRONMENTS.md)
