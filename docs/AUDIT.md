# Auditoría de actividad

`IAuditService` registra eventos de acceso, autenticación, sesiones y administración con una taxonomía estable. Los módulos pueden agregar eventos explícitos y utilizar el contexto de solicitud. Las escrituras críticas registran el evento dentro de la misma transacción que el cambio. Los rechazos se intentan registrar en un contexto EF separado. Los fallos al persistir un rechazo se notifican en el logging técnico.

Cada fila registra actor, roles y nivel históricos, objetivo, sesión, correlación, tipo, módulo, acción, entidad, método, plantilla de ruta, estado HTTP, resultado, IP, agente resumido, duración y fecha UTC. El actor anónimo queda nulo. La comparación de valores antes y después admite estado, responsable, nivel, roles y permisos. Los secretos, hashes de contraseñas, encabezados de autenticación y parámetros de URL se excluyen de los eventos. Los recursos estáticos y health checks quedan fuera del módulo.

La auditoría incluye login y fallos, bloqueo y desbloqueo administrativo, cambio de dirección de correo, cambios y restablecimientos de contraseña, TOTP, sesiones y reutilización de refresh, usuarios, roles, permisos, cambios jerárquicos, consultas sensibles, configuración y exportación. Todos los roles generan actividad. Los eventos quedan disponibles en listados, consulta individual, filtros, contadores y exportación JSON de hasta 5000 filas. La API carece de operaciones de edición y borrado de auditoría.

Los resultados se filtran en SQL por permiso, rama actual y audiencia histórica. Un administrador de una rama nueva no gana acceso a eventos históricos ajenos a esa rama. Los índices cubren fecha, actor, módulo, resultado y audiencia. Conservá los respaldos y protegé el acceso de administración de SQL Server, que tiene privilegios fuera de las políticas de la aplicación. [Modelo SQL](DATABASE-MODEL.md) · [Logging técnico](LOGGING.md)

El restablecimiento administrativo registra la acción `Users.PasswordReset` con el actor, el usuario afectado y la correlación. La contraseña temporal y los tokens se excluyen. Los eventos históricos de las funciones retiradas permanecen disponibles con los mismos controles de acceso.
