# Configuración local

## Requisitos comprobados

| Herramienta | Versión comprobada | Uso |
|---|---|---|
| .NET SDK | 11.0.100 | Restaurar, compilar y ejecutar la API `net11.0` |
| Node.js | 26.13.1 | Ejecutar Angular CLI y Express |
| npm | 12.2.3 | Instalar el lockfile y ejecutar scripts Angular |
| Git | Git para Windows | Obtener y versionar el proyecto |

Comprueba tu instalación con `dotnet --list-sdks`, `node --version`, `npm --version` y `git --version`. El SDK incluye el runtime ASP.NET Core correspondiente. Consulta la tabla oficial si utilizas otra versión de Node.js. [Compatibilidad de Angular](https://angular.dev/reference/versions)

```powershell
git clone https://github.com/carlosmartin667/cmmc.git
Set-Location cmmc
```

## API

Desde la raíz del repositorio, restaura, compila y ejecuta la API.

```powershell
Set-Location backend/cmmcBackend
dotnet restore cmmcBackend.slnx
dotnet build cmmcBackend.slnx --no-restore
dotnet run --project cmmcBackend/cmmcBackend.csproj --no-build --launch-profile http
```

Para HTTPS, detén el perfil anterior y comprueba el certificado de desarrollo. Si falta un certificado de confianza, `dotnet dev-certs https --trust` permite crearlo o confiar en él para el usuario local. El entorno puede pedir confirmación. [Certificados de desarrollo de .NET](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-dev-certs)

```powershell
dotnet dev-certs https --check --trust
dotnet run --project cmmcBackend/cmmcBackend.csproj --no-build --launch-profile https
```

Si el iniciador no abre el navegador, usa la [dirección del perfil](BACKEND.md#perfiles-locales) con la ruta `/swagger`. Desde otra terminal, una solicitud HTTP comprueba la respuesta de la API.

```powershell
Invoke-RestMethod http://localhost:5268/WeatherForecast
```

## Frontend

En otra terminal, desde la raíz del repositorio.

```powershell
Set-Location frontend/cmmcFrontend
npm ci
npm run build
npm test -- --watch=false
npm start
```

Abre [http://localhost:4200/](http://localhost:4200/). Para comprobar Express y el resultado del prerenderizado, usa el [comando del build con Express](FRONTEND.md#ejecución-del-build-con-express).
