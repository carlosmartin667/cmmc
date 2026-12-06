# Instrucciones para agentes de CMMC

## Alcance y arquitectura

- Mantén Angular 22 y .NET 11. Solicita autorización expresa antes de cambiar cualquiera de esas versiones principales.
- Prioriza la documentación oficial y verifica las versiones contra los manifiestos y las herramientas instaladas.
- Mantén una arquitectura limpia, modular, mantenible y escalable. Trabaja dentro de los límites descritos en [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
- Mantén el acceso limitado al entorno local de desarrollo. Trata el despliegue público como trabajo independiente.
- Protege los nuevos endpoints con JWT y valida permisos, estado de sesión y alcance en el backend. Aplica el alcance antes de filtrar, paginar, contar o exportar.
- Registra las acciones relevantes mediante `IAuditService`. Guarda solo campos permitidos y correlaciona la auditoría con el logging técnico. [Auditoría](docs/AUDIT.md)
- Evita dependencias innecesarias. Justifica cualquier herramienta de terceros y solicita autorización antes de introducirla.
- Limita las funcionalidades y los cambios al trabajo solicitado. Evita las refactorizaciones sin una necesidad concreta.

## Entorno y repositorio

- Solicita autorización antes de modificar la configuración global del equipo o de instalar, habilitar, deshabilitar o eliminar herramientas, extensiones, plugins o servidores MCP.
- Mantén credenciales, certificados privados, tokens e información sensible fuera de Git y verifica los archivos preparados antes de publicar en GitHub.
- Usa SQL Server y conserva la base `cmmcDB` existente. Para un cambio de edición de la instancia, verifica la copia de los datos y de la configuración antes de ejecutar Setup sobre la instancia existente. Gestiona la conexión mediante configuración local y revisa cualquier migración antes de aplicarla. [docs/DATABASE.md](docs/DATABASE.md)
- Conserva el código productivo, las configuraciones necesarias, la documentación y los archivos existentes que correspondan al proyecto, incluidas sus licencias.
- Ejecuta las nuevas pruebas auxiliares fuera del repositorio. Mantén allí los archivos, scripts, proyectos y código temporales usados para probar y elimina los generados por tu tarea al terminar.
- Preserva las suites de pruebas existentes. Solicita autorización antes de modificarlas o eliminarlas.

## Validación y entrega

- Actualiza la documentación afectada por cambios relevantes.
- Verifica la compilación y el funcionamiento real mediante los puntos de entrada habituales antes de dar por terminada una tarea. Usa [docs/SETUP.md](docs/SETUP.md) como referencia.
- Informa los problemas, las limitaciones y las decisiones técnicas tomadas. Reporta como exitosas únicamente las pruebas que ejecutaste y que completaron correctamente.
- Registra resultados de CI y SonarQube con su revisión y alcance. Conserva las métricas y las reglas de calidad sin alterar umbrales para aprobar un análisis.
