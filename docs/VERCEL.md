# Vercel Hobby

Los proyectos usan la región iad1 y la protección estándar de Preview. El backend ejecutó Kestrel con el [runtime de contenedores](https://vercel.com/docs/functions/runtimes/container) y respondió 200 en los dos controles de salud, Swagger y OpenAPI. [Límites](COSTS.md)

## Aislamiento de Development

Vercel asigna la [primera entrega de cada proyecto](https://vercel.com/docs/deployments/environments#first-deployment) a Production. La primera API de `dev` quedó en ese destino y falló al arrancar. Una regla de firewall en `cmmc-backend` deniega el tráfico del ambiente `production`. Se verificó HTTP 403 en las cuatro direcciones de esa revisión. La primera entrega de la interfaz solo sirve un 404 vacío en la raíz. Mantener los bloqueos hasta que se autorice un cambio de ambiente. [Pausa y compilaciones de Preview](https://vercel.com/docs/spend-management)

Para Development, una solicitud anónima debe redirigir al inicio de sesión de Vercel. Tras autenticar al colaborador se exige la sesión de la aplicación en las rutas privadas. Las comprobaciones de Actions validan la protección antes de publicar cada alias y tras asignarlo. Si Vercel indica `BLOCKED`, revisar el proyecto antes de solicitar otro intento. Solo en la primera consulta a un alias recién asignado se reintenta un 404, hasta diez solicitudes espaciadas tres segundos.

La primera regla de Angular dirige `/api/:path*` a `api/proxy.mjs`. La función conserva la ruta solicitada y su consulta. El fallback CSR sirve las rutas de navegación. Verificar que `/api/auth/me` sin sesión de la aplicación devuelva 401 a través del proxy con Preview autenticada. Un 404 de la plataforma impide publicar el alias del frontend.

| Proyecto | Root Directory del proyecto | Configuración |
|---|---|---|
| cmmc-backend | backend/cmmcBackend | Dockerfile, PORT 8080, ASP.NET Core 11 |
| cmmc-frontend | frontend/cmmcFrontend | Node 26.x, npm ci, node build-vercel.mjs, dist/cmmcFrontend/browser |

Ambos proyectos se vincularon a GitHub. Los dos `vercel.json` desactivan las entregas Git automáticas. La API REST de Vercel recibe la revisión verificada desde [GitHub Actions](CI-CD.md). Cada proyecto aplica su subdirectorio. Mantener las credenciales de Preview limitadas a la rama y verificar que un push no dispare una segunda compilación.

La interfaz usa `node build-vercel.mjs` en Vercel. Para dev toma el origen público de los enlaces Swagger y OpenAPI de la variable del backend. La navegación a páginas privadas usa el índice CSR. El proxy del frontend se dirige al alias HTTPS verificado del backend. [Seguridad](SECURITY.md)

El [script de entrega](../scripts/deploy-vercel.mjs) usa los endpoints de despliegues y alias de Vercel. Las comprobaciones de Preview emplean los secretos de automatización por cabecera. La habilitación de dev requiere revisar los alias en la plataforma, el acceso desde el navegador y el acceso anónimo conforme a la protección activa. Registrar los enlaces solo después de obtener una respuesta válida.
