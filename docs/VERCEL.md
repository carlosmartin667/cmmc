# Vercel Hobby

Los proyectos se crearon con región iad1 y protección estándar de Preview. [Container Runtime](https://vercel.com/docs/functions/runtimes/container) está en beta para todos los planes. El proyecto backend aceptó el framework container. Falta validar una ejecución real. [Límites](COSTS.md)

| Proyecto | Root Directory del proyecto | Configuración |
|---|---|---|
| cmmc-backend | backend/cmmcBackend | Dockerfile, PORT 8080, ASP.NET Core 11 |
| cmmc-frontend | frontend/cmmcFrontend | Node 26.x, npm ci, npm run build, dist/cmmcFrontend/browser |

La CLI se ejecuta desde la raíz del repositorio. Cada proyecto aplica su propio subdirectorio. El bloqueo adicional de builds Git se configura en el panel para cubrir también las ramas que aún carecen de configuración de Vercel. Los dos `vercel.json` desactivan despliegues Git nativos. [La CLI](https://vercel.com/docs/cli/deploy) transmite la referencia y SHA de GitHub. La integración Git es necesaria para asignaciones Preview por rama en estos proyectos. No definir secretos Preview generales.

Solo se prerenderiza ingresar. Las rutas privadas usan `index.csr.html`, lazy loading y respuestas sin caché. Express permanece disponible localmente. La función Node de `api/` reenvía por HTTPS a la URL de la revisión verificada. [Contrato de seguridad](SECURITY.md)

El [script](../scripts/deploy-vercel.sh) comprueba live, ready, rutas Angular y 401 anónimo antes de asignar alias. Para producción usa `--prod --skip-domain` y después `promote`. Comprobar en el panel si Deployment Checks está disponible sin pago antes de habilitarlo. No está configurado. La protección de Preview debe mantenerse incluso al asignar un alias. No publicar un alias que resulte accesible sin autenticación.
