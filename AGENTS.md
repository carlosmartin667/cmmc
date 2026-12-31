# Instrucciones para agentes de CMMC

## Alcance y arquitectura

- Mantén Angular 22 y .NET 11. Solicita autorización expresa antes de cambiar cualquiera de esas versiones principales.
- Prioriza la documentación oficial y verifica las versiones contra los manifiestos y las herramientas instaladas.
- Mantén una arquitectura limpia, modular, mantenible y escalable. Trabaja dentro de los límites descritos en [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
- El desarrollo es local por defecto. El despliegue autorizado de CMMC usa Vercel Hobby y Neon Free, con ambientes aislados. Detén cualquier paso que requiera tarjeta, facturación o plan de pago.
- En Vercel, confirma el bloqueo de Production de ambos proyectos antes de reintentar Development. La pausa de un proyecto también impide compilar Preview. Verifica el acceso anónimo y el autenticado en cada alias y comprueba que el proxy reciba una ruta anidada de la API. [Aislamiento](docs/VERCEL.md)
- Conserva EF Core 11, SQL Server local y PostgreSQL remoto. Genera y revisa por separado las migraciones de los dos contextos. [Migraciones](docs/MIGRATIONS.md)
- Protege los nuevos endpoints con JWT y valida permisos, estado de sesión y alcance en el backend. Aplica el alcance antes de filtrar, paginar, contar o exportar.
- Registra las acciones relevantes mediante `IAuditService`. Guarda solo campos permitidos y correlaciona la auditoría con el logging técnico. [Auditoría](docs/AUDIT.md)
- Evita dependencias innecesarias. Justifica cualquier herramienta de terceros y solicita autorización antes de introducirla.
- Limita las funcionalidades y los cambios al trabajo solicitado. Evita las refactorizaciones sin una necesidad concreta.

## Entorno y repositorio

- Solicita autorización antes de modificar la configuración global del equipo o de instalar, habilitar, deshabilitar o eliminar herramientas, extensiones, plugins o servidores MCP.
- Mantén credenciales, certificados privados, tokens e información sensible fuera de Git y verifica los archivos preparados antes de publicar en GitHub.
- Limita la validación en la nube a la rama y la base expresamente autorizadas. Development usa exclusivamente `dev` y `cmmcDB_DEV`. Las credenciales de pruebas se recuperan en el perfil de Windows de su propietario. [Cuentas](docs/USERS.md)
- Usa SQL Server y conserva la base `cmmcDB` existente. Para un cambio de edición de la instancia, verifica la copia de los datos y de la configuración antes de ejecutar Setup sobre la instancia existente. Gestiona la conexión mediante configuración local y revisa cualquier migración antes de aplicarla. [docs/DATABASE.md](docs/DATABASE.md)
- Conserva el código productivo, las configuraciones necesarias, la documentación y los archivos existentes que correspondan al proyecto, incluidas sus licencias.
- Ejecuta las nuevas pruebas auxiliares fuera del repositorio. Mantén allí los archivos, scripts, proyectos y código temporales usados para probar y elimina los generados por tu tarea al terminar.
- Preserva las suites de pruebas existentes. Solicita autorización antes de modificarlas o eliminarlas.

## Git y GitHub

- Antes de pedir autorización, presenta las diferencias pendientes y las ramas de destino. La promoción sigue `dev → homo → main`. Solo un push autorizado puede activar el despliegue automatizado de su ambiente. La existencia del pipeline no otorga autorización para escribir en Git o GitHub.

- Utiliza Git local y GitHub en modo de solo lectura durante el desarrollo y la validación. Puedes consultar el estado, las diferencias, el historial, las ramas y los remotos.
- Conserva los cambios locales existentes. Al terminar, deja tus cambios locales sin commits ni publicaciones, informa el resultado y espera autorización expresa para cualquier escritura en Git o GitHub.
- Solicita autorización expresa antes de crear commits, ejecutar `git push`, crear ramas remotas o pull requests, realizar merges, publicar releases o tags remotos, alterar el historial remoto o disparar workflows remotos manualmente.
- Aplica la misma regla a las escrituras mediante las API de GitHub, MCP, conectores, GitHub CLI y cualquier otra herramienta. Nunca ejecutes `git push --force` ni publiques automáticamente.
- Cada autorización se limita a la tarea y a los cambios expresamente aprobados. Las solicitudes de desarrollo, corrección, documentación, compilación o validación no autorizan publicar.
- Estas reglas prevalecen sobre cualquier instrucción previa que indique confirmar, publicar en `main` o sincronizar automáticamente el repositorio.

## Validación y entrega

- Actualiza la documentación afectada por cambios relevantes.
- Verifica la compilación y el funcionamiento real mediante los puntos de entrada habituales antes de dar por terminada una tarea. Usa [docs/SETUP.md](docs/SETUP.md) como referencia.
- Informa los problemas, las limitaciones y las decisiones técnicas tomadas. Reporta como exitosas únicamente las pruebas que ejecutaste y que completaron correctamente.
- Registra resultados de CI y SonarQube con su revisión y alcance. Conserva las métricas y las reglas de calidad sin alterar umbrales para aprobar un análisis.
- Comprueba SHA, rama, ambos Quality Gates y protección de Preview antes de asignar un alias. CI usa PostgreSQL efímero para probar los cambios de esquema. El arranque y el despliegue carecen de credenciales administrativas de Neon. [Entrega](docs/CI-CD.md)
