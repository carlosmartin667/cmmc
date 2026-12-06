# Frontend Angular

`src/app/core` concentra los servicios de preferencias y estado y el interceptor del cliente HTTP. `layouts/main-layout` gestiona el espacio de trabajo, `features` contiene el panel y la pantalla de estado, y `shared` contiene los componentes visuales reutilizados. Las rutas funcionales se cargan bajo demanda. La compilación exige TypeScript y plantillas estrictas.

| Comando en `frontend/cmmcFrontend` | Resultado |
|---|---|
| `npm ci` | Instala el lockfile |
| `npm start -- --ssl --ssl-cert ruta.pem --ssl-key ruta.key` | Sirve Angular en [https://localhost:4200/](https://localhost:4200/) |
| `npm run typecheck` | Comprueba TypeScript de aplicación y pruebas |
| `npm run lint` | Analiza TypeScript y plantillas, incluidas reglas de accesibilidad |
| `npm test -- --watch=false` | Ejecuta las pruebas existentes |
| `npm run test:coverage` | Genera LCOV y el resumen de Vitest |
| `npm run build -- --configuration development` | Compila en modo de desarrollo |
| `npm run build` | Genera el build de producción bajo `dist/cmmcFrontend/` |

`src/environments/` declara la URL HTTPS de la API y los enlaces de documentación. Angular y Express usan orígenes de desarrollo autorizados en CORS. El interceptor de estado cancela la solicitud tras seis segundos sin recibir un evento HTTP nuevo. La pantalla presenta disponibilidad de la API y de SQL en indicadores independientes.

Las pantallas privadas incluyen perfil, seguridad, sesiones, actividad, usuarios, roles y permisos, jerarquía, auditoría, configuración y estado del sistema. Los guards y la navegación consultan el perfil. Las políticas de la API aplican los controles efectivos. [Autenticación](AUTHENTICATION.md) · [Autorización](AUTHORIZATION.md)

## Express y prerenderizado

El servidor Express conserva el renderizado Angular. Prerenderiza `/ingresar` y `/recuperar`. Las rutas privadas reciben una página base sin información de sesión y la aplicación las completa en el navegador. Las rutas desconocidas devuelven HTTP `404`. Express escucha en HTTPS en `localhost`, con host restringido y sin caché de respuestas privadas.

```powershell
$env:CMMC_TLS_CERT = "$env:USERPROFILE/CMMC-local/tls/localhost.pem"
$env:CMMC_TLS_KEY = "$env:USERPROFILE/CMMC-local/tls/localhost.key"
npm run serve:ssr:cmmcFrontend
```

Abre [https://localhost:4000/ingresar](https://localhost:4000/ingresar). `PORT` permite elegir un puerto distinto para el proceso. Si cambia el origen, actualiza la lista de orígenes permitidos de la API. [Perfiles y CORS](BACKEND.md)
