# Dependencias

## Pruebas de Development

CMMC.Tests usa el SDK de pruebas de Microsoft para descubrir casos xUnit y el adaptador de Visual Studio para ejecutarlos. La integración de Coverlet recoge las ramas de las pruebas unitarias. Las cuatro referencias se limitan al proyecto de pruebas y aparecen con su versión en [el manifiesto](../backend/cmmcBackend/CMMC.Tests/CMMC.Tests.csproj). El contenedor de la API publica solo el proyecto de aplicación. El proxy y el servidor Express usan node:test. Para la auditoría de npm se actualizó minimatch y su árbol transitivo en el archivo de bloqueo.


Las versiones de Angular corresponden a `package-lock.json` (formato 3) tras `npm ci`. Las versiones .NET corresponden al inventario de NuGet del proyecto restaurado.

## Frontend

| Dependencia | Versión resuelta | Uso |
|---|---|---|
| `@angular/common`, `compiler`, `core`, `forms`, `platform-browser`, `platform-server`, `router` | 22.3.2 | Runtime, compilación, rutas y renderizado de Angular |
| `@angular/ssr` | 22.3.0 | Renderizado y prerenderizado del servidor |
| Express | 5.3.0 | Servidor Node.js |
| RxJS | 7.8.2 | Utilidades reactivas y timeout de inactividad de solicitudes HTTP |
| tslib | 2.9.1 | Funciones auxiliares de TypeScript |
| `@angular/build`, `@angular/cli` | 22.3.0 | Compilación, servidor de desarrollo y ejecución de pruebas |
| `@angular/compiler-cli` | 22.3.2 | Compilador Angular para la cadena de herramientas |
| TypeScript | 6.0.3 | Compilación de TypeScript |
| `@types/express` | 5.0.6 | Tipos de Express |
| `@types/node` | 22.20.7 | Tipos de Node.js |
| Vitest | 5.1.2 | Pruebas unitarias |
| jsdom | 31.0.1 | DOM para las pruebas |
| Prettier | 3.10.2 | Formato de código |
| `@tabler/core` | 1.8.1 | Parciales Sass de Tabler y Bootstrap |
| `@tabler/icons` | 3.55.0 | SVG del sistema visual |
| ESLint y `@eslint/js` | 10.16.0 y 10.0.1 | Linting base |
| Angular ESLint y TypeScript ESLint | 22.8.0 y 8.74.0 | Reglas TypeScript, plantillas y accesibilidad |
| `@vitest/coverage-v8` | 5.1.2 | Informe de cobertura de las pruebas existentes |

Node.js 26.13.1, TypeScript 6.0.3 y RxJS 7.8.2 cumplen los intervalos publicados para Angular 22. npm 12.2.3 coincide con `packageManager`. [Compatibilidad oficial](https://angular.dev/reference/versions)

## Backend

| Paquete | Versión | Relación y uso |
|---|---|---|
| `Microsoft.AspNetCore.OpenApi` | 11.0.1 | Directo, generación y publicación de OpenAPI |
| `Microsoft.OpenApi` | 3.11.0 | Transitivo, modelo y serialización del documento |
| `Swashbuckle.AspNetCore.SwaggerUI` | 11.0.1 | Directo, middleware de Swagger UI para .NET 11 |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 11.0.1 | Directo en API, validación de JWT Bearer |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 11.0.1 | Directo en Infrastructure, cuentas y almacenes Identity |
| `Microsoft.EntityFrameworkCore.SqlServer` | 11.0.1 | Directo en Infrastructure, proveedor oficial de persistencia |
| `Microsoft.EntityFrameworkCore.Design` | 11.0.1 | Directo y privado en API, soporte de diseño de EF |
| `Microsoft.Data.SqlClient` | 7.1.2 | Transitivo, cliente de SQL Server |
| `Serilog.AspNetCore` | 11.0.1 | Integración de ILogger con consola JSON en Vercel |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 11.0.0 | Proveedor estable EF Core 11 para PostgreSQL |
| `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` | 11.0.1 | Persistencia del anillo de claves en el modelo PostgreSQL |
| `Microsoft.Bcl.Cryptography` | 11.0.1 | Referencia privada para mantener el parche de seguridad |
| `dotnet-ef` | 11.0.0 | Herramienta local declarada en el manifiesto, para inspección y migraciones |

ASP.NET Core genera OpenAPI y el paquete Swagger UI aporta la interfaz. EF Core permite conectar con el motor y preparar migraciones para entidades futuras. SonarScanner CLI y SonarScanner para .NET se ejecutan como herramientas de análisis separadas del runtime de CMMC. [Análisis local](SONARQUBE.md)

El retiro del envío de correo no modifica los manifiestos. El código retirado usaba una biblioteca estándar de .NET y carecía de paquetes exclusivos de envío.

[Inventario y licencia de la copia de Tabler](TEMPLATE.md)
