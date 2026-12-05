# Frontend Angular

La aplicación vive en `frontend/cmmcFrontend/`. Angular CLI configura los targets `build`, `serve` y `test` en `angular.json`. La interfaz inicial reside en `src/app/`, los estilos globales en `src/styles.css` y los archivos públicos en `public/`.

`src/app/app.routes.ts` tiene una lista de rutas vacía. La configuración del servidor usa `RenderMode.Prerender`. El build de producción verificado generó una ruta estática, los paquetes del navegador, el servidor Node.js y `3rdpartylicenses.txt` bajo `dist/cmmcFrontend/`.

## Comandos

Ejecuta estos comandos en el directorio de la aplicación.

| Comando | Resultado |
|---|---|
| `npm ci` | Instala las dependencias resueltas en `package-lock.json` |
| `npm start` | Ejecuta el servidor de desarrollo en [http://localhost:4200/](http://localhost:4200/) |
| `npm run build` | Compila con la configuración `production` |
| `npm test -- --watch=false` | Ejecuta una vez la suite existente con Vitest y jsdom |

## Ejecución del build con Express

Después de compilar, autoriza `localhost` para el proceso que ejecuta Express y abre [http://localhost:4000/](http://localhost:4000/).

```powershell
$env:NG_ALLOWED_HOSTS = 'localhost'
npm run serve:ssr:cmmcFrontend
```

`PORT` permite elegir el puerto y su valor por defecto es `4000`. El build conserva una lista de hosts vacía. En la comprobación local, Express devolvió `400` con esa lista y con la entrada `localhost:4000`. Con `NG_ALLOWED_HOSTS=localhost` sirvió la página y su JavaScript con `200`. [Validación de hosts en Angular](https://angular.dev/best-practices/security#preventing-server-side-request-forgery-ssrf)

La instalación con npm 12.2.3 reportó cuatro scripts de instalación bloqueados por `allowScripts`. La compilación, las dos pruebas y ambos modos de ejecución funcionaron con esa política.

[Versiones y dependencias](DEPENDENCIES.md) · [Estado de Tabler](TEMPLATE.md)
