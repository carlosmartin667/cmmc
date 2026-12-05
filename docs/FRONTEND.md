# Frontend Angular

`src/app/core` concentra los servicios de preferencias y estado y el interceptor del cliente HTTP. `layouts/main-layout` gestiona el espacio de trabajo, `features` contiene el panel y la pantalla de estado, y `shared` contiene los componentes visuales reutilizados. Las rutas funcionales se cargan bajo demanda. La compilación exige TypeScript y plantillas estrictas.

| Comando en `frontend/cmmcFrontend` | Resultado |
|---|---|
| `npm ci` | Instala el lockfile |
| `npm start` | Sirve Angular en [http://localhost:4200/](http://localhost:4200/) |
| `npm run typecheck` | Comprueba TypeScript de aplicación y pruebas |
| `npm run lint` | Analiza TypeScript y plantillas, incluidas reglas de accesibilidad |
| `npm test -- --watch=false` | Ejecuta las pruebas existentes |
| `npm run test:coverage` | Genera LCOV y el resumen de Vitest |
| `npm run build -- --configuration development` | Compila en modo de desarrollo |
| `npm run build` | Genera el build de producción bajo `dist/cmmcFrontend/` |

`src/environments/` declara la URL base y los enlaces de documentación. En `ng serve`, el proxy reenvía `/api/**` a `http://localhost:5268`. El build probado en Express usa esa misma API de forma directa y el origen exacto autorizado. Las comprobaciones se ejecutan en el navegador después de renderizar, por lo que el prerenderizado funciona con la API detenida. El interceptor tiene un límite de seis segundos. La pantalla permite cancelar la solicitud y presenta la API y la base como estados separados.

## Express y prerenderizado

El servidor Express conserva el renderizado Angular. El build prerenderiza `/` y `/estado` y devuelve una página de error con HTTP `404` para una ruta desconocida. Express escucha en `localhost` y limita el host mediante la configuración de Angular.

```powershell
$env:NG_ALLOWED_HOSTS = 'localhost'
npm run serve:ssr:cmmcFrontend
```

Abre [http://localhost:4000/](http://localhost:4000/). `PORT` permite elegir un puerto distinto para el proceso. Si cambias el origen desde el que el navegador llama a la API, actualiza la lista de orígenes permitidos del backend. [Perfiles y CORS](BACKEND.md)
