# Vercel Hobby

Los proyectos se crearon con región iad1 y protección estándar de Preview. [Container Runtime](https://vercel.com/docs/functions/runtimes/container) está en beta para todos los planes. El proyecto backend aceptó el framework container. Falta validar una ejecución real. [Límites](COSTS.md)

| Proyecto | Root Directory del proyecto | Configuración |
|---|---|---|
| cmmc-backend | backend/cmmcBackend | Dockerfile, PORT 8080, ASP.NET Core 11 |
| cmmc-frontend | frontend/cmmcFrontend | Node 26.x, npm ci, node build-vercel.mjs, dist/cmmcFrontend/browser |

Ambos proyectos se vincularon a GitHub. Los dos `vercel.json` desactivan las entregas Git automáticas. La API REST de Vercel recibe la revisión verificada desde [GitHub Actions](CI-CD.md). Cada proyecto aplica su subdirectorio. Mantener las credenciales de Preview limitadas a la rama y verificar que un push no dispare una segunda compilación.

La interfaz usa `node build-vercel.mjs` en Vercel. Para dev toma el origen público de los enlaces Swagger y OpenAPI de la variable del backend. La navegación a páginas privadas usa el índice CSR. El proxy del frontend se dirige al alias HTTPS verificado del backend. [Seguridad](SECURITY.md)

El [script de entrega](../scripts/deploy-vercel.mjs) usa los endpoints de despliegues y alias de Vercel. Las comprobaciones de Preview emplean los secretos de automatización por cabecera. La habilitación de dev requiere revisar los alias en la plataforma, el acceso desde el navegador y el acceso anónimo conforme a la protección activa. Registrar los enlaces solo después de obtener una respuesta válida.
