# Frontend Angular

`src/app/core` concentra los servicios de preferencias y estado y el interceptor del cliente HTTP. `layouts/main-layout` gestiona el espacio de trabajo, `features` contiene el panel y la pantalla de estado, y `shared` contiene los componentes visuales reutilizados. Las rutas funcionales se cargan bajo demanda. La compilación exige TypeScript y plantillas estrictas.

| Comando en `frontend/cmmcFrontend` | Resultado |
|---|---|
| `npm ci` | Instala el lockfile |
| `npm start` | Sirve Angular y el proxy en [https://localhost:4200/](https://localhost:4200/) |
| `npm run typecheck` | Comprueba TypeScript de aplicación y pruebas |
| `npm run lint` | Analiza TypeScript y plantillas, incluidas reglas de accesibilidad |
| `npm test -- --watch=false` | Ejecuta las pruebas existentes |
| `npm run test:coverage` | Genera LCOV y el resumen de Vitest |
| `npm run build -- --configuration development` | Compila en modo de desarrollo |
| `npm run build` | Genera el build de producción bajo `dist/cmmcFrontend/` |

`src/environments/` usa la ruta relativa `/api` y conserva los enlaces de documentación de la API. Angular 22 reenvía `/api/**` mediante el proxy de Vite configurado en `proxy.conf.json`. El destino es `https://localhost:7268` con verificación de certificado. Reinicia `npm start` al cambiar el proxy. El interceptor de estado aplica su plazo de seis segundos de inactividad y la pantalla distingue API y SQL. [Proxy de Angular](https://angular.dev/tools/cli/serve#proxying-to-a-backend-server)

Las pantallas privadas incluyen perfil, seguridad, sesiones, actividad, usuarios, roles y permisos, jerarquía, auditoría, configuración y estado del sistema. Los guards y la navegación consultan el perfil. Las políticas de la API aplican los controles efectivos. [Autenticación](AUTHENTICATION.md) · [Autorización](AUTHORIZATION.md)

## Express y prerenderizado

El servidor Express conserva el renderizado Angular y prerenderiza `/ingresar`. Las rutas privadas reciben una página base sin información de sesión y se completan en el navegador. Las rutas desconocidas devuelven HTTP `404`. Express atiende `/api` antes de archivos estáticos y SSR. Preserva el origen, las credenciales y los encabezados de CSRF y correlación. El proxy mantiene TLS hasta la API y desactiva la caché de esas respuestas.

```powershell
npm run build
npm run serve:ssr:cmmcFrontend
```

Abre [https://localhost:4000/ingresar](https://localhost:4000/ingresar). Si elegís otro puerto con `PORT`, registra su origen HTTPS exacto en la lista permitida de la API. [Certificados](SETUP.md#frontend) · [Perfiles y CORS](BACKEND.md)


## Development en Vercel

El cliente de Angular usa `/api` en su propio origen. La función Node permite solo rutas de la API en el destino HTTPS aprobado. En la compilación de dev [build-vercel.mjs](../frontend/cmmcFrontend/build-vercel.mjs) incorpora el origen de la documentación pública de la API. El panel muestra los enlaces solo si hay un origen. npm start conserva los enlaces al puerto local de Kestrel. [Pruebas](DEPLOYMENT.md) · [Seguridad](SECURITY.md)
