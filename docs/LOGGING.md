# Logging técnico

ASP.NET Core usa `ILogger<T>` y logging estructurado de consola. Registra el ciclo de vida del host, excepciones, errores de conexión, respuestas HTTP y latencia por plantilla de ruta. La respuesta incluye `X-Correlation-ID` y las operaciones de la API incorporan el identificador en su ámbito de logging. `CorrelationId` también acompaña el evento de auditoría.

Los niveles Trace, Debug, Information, Warning, Error y Critical se controlan mediante `Logging:LogLevel`. Los comandos EF tienen nivel Warning de forma predeterminada. Los flujos de correo registran el tipo de error de entrega y los diagnósticos de autenticación evitan cuerpos de solicitud, tokens y credenciales.

El entorno local usa salida de consola. Para operación persistente, la captura, rotación y retención corresponden al supervisor del proceso o al recolector de logs autorizado. La auditoría de usuarios permanece en SQL Server, con su propio modelo y controles de acceso. [Auditoría](AUDIT.md)
