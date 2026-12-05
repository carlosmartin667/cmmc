# Dependencias

Las versiones de Angular corresponden a `package-lock.json` (formato 3) tras `npm ci`. Las versiones .NET corresponden al inventario de NuGet del proyecto restaurado.

## Frontend

| Dependencia | Versión resuelta | Uso |
|---|---|---|
| `@angular/common`, `compiler`, `core`, `forms`, `platform-browser`, `platform-server`, `router` | 22.3.2 | Runtime, compilación, rutas y renderizado de Angular |
| `@angular/ssr` | 22.3.0 | Renderizado y prerenderizado del servidor |
| Express | 5.3.0 | Servidor Node.js |
| RxJS | 7.8.2 | Utilidades reactivas |
| tslib | 2.9.1 | Funciones auxiliares de TypeScript |
| `@angular/build`, `@angular/cli` | 22.3.0 | Compilación, servidor de desarrollo y ejecución de pruebas |
| `@angular/compiler-cli` | 22.3.2 | Compilador Angular para la cadena de herramientas |
| TypeScript | 6.0.3 | Compilación de TypeScript |
| `@types/express` | 5.0.6 | Tipos de Express |
| `@types/node` | 22.20.7 | Tipos de Node.js |
| Vitest | 5.1.2 | Pruebas unitarias |
| jsdom | 31.0.1 | DOM para las pruebas |
| Prettier | 3.10.2 | Formato de código |

Node.js 26.13.1, TypeScript 6.0.3 y RxJS 7.8.2 cumplen los intervalos publicados para Angular 22. npm 12.2.3 coincide con `packageManager`. [Compatibilidad oficial](https://angular.dev/reference/versions)

## Backend

| Paquete | Versión | Relación y uso |
|---|---|---|
| `Microsoft.AspNetCore.OpenApi` | 11.0.0 | Directo, generación y publicación de OpenAPI |
| `Microsoft.OpenApi` | 3.11.0 | Transitivo, modelo y serialización del documento |
| `Swashbuckle.AspNetCore.SwaggerUI` | 11.0.1 | Directo, middleware de Swagger UI para .NET 11 |

Swagger UI es la única dependencia nueva del proyecto. Su paquete específico aporta la interfaz y los recursos embebidos. ASP.NET Core mantiene la generación del documento. [Paquete NuGet](https://www.nuget.org/packages/Swashbuckle.AspNetCore.SwaggerUI/11.0.1)

[Inventario y licencia de la copia de Tabler](TEMPLATE.md)
