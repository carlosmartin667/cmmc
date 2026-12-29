# Ramas y protección

Las ramas `dev` y `homo` se crearon desde `2278fc3` de main. Publicar primero los cambios revisados en dev. Usar PR internos de dev a homo y de homo a main. El job `promotion` rechaza otros orígenes para estas dos ramas.

En GitHub configurar reglas para impedir borrados y force push, exigir PR, resolución de conversaciones y controles de promoción, frontend y backend. Seleccionar los nombres que GitHub registre tras la primera ejecución válida. Restringir cada Environment a su rama y exigir revisión de producción por una persona autorizada. Evitar que un PR pueda modificar workflows y obtener secretos sin revisión. [Protecciones de GitHub](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches)

Verificar las reglas remotas al cambiar las validaciones obligatorias. La definición del workflow de cada rama corresponde al código que haya recibido por promoción. Mantener desactivado el despliegue. Cada escritura, PR, merge y ejecución manual exige autorización según [AGENTS.md](../AGENTS.md).
