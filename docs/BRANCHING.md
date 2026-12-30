# Ramas y protección

Las ramas `dev` y `homo` se crearon desde `2278fc3` de main. Publicar primero los cambios revisados en dev. Usar PR internos de dev a homo y de homo a main. El job `promotion` rechaza otros orígenes para estas dos ramas.

Se verificaron las reglas de las tres ramas, con protección frente a borrados y escrituras no fast-forward. dev requiere los estados de promotion, frontend y backend. Comprobar los nombres resultantes en GitHub Actions antes de modificar cualquier regla. Los destinos Homologación y Producción permanecen bloqueados. [Protecciones de GitHub](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches)

Verificar las reglas remotas al cambiar las validaciones obligatorias. La definición del workflow de cada rama corresponde al código que haya recibido por promoción. Limitar la habilitación de entrega a Development al recibir autorización de publicación. Cada escritura, PR, merge y ejecución manual exige autorización según [AGENTS.md](../AGENTS.md).
