# Seguridad de los ambientes

CMMC usa Identity, JWT RS256, TOTP y permisos dinámicos. El alta y el restablecimiento son administrativos. La documentación se habilita en Development local y en la rama dev de Preview protegido. En Vercel ASP.NET Core usa Production y comprueba la combinación de rama, proyecto y base antes de aceptar tráfico.

La función de `/api` acepta destinos HTTPS de Vercel establecidos por el despliegue. Verifica rama y entorno, reemplaza los encabezados internos de proxy y cliente y permite solo la cookie de renovación en rutas de autenticación. Se debe verificar que la plataforma sobrescriba la IP de origen. La API requiere el secreto compartido antes de confiar en esa IP o en el esquema HTTPS. Las comprobaciones de salud no incluyen datos de usuario.

La cookie `__Secure-CmmcRefresh` usa Secure, HttpOnly, SameSite Strict y ruta /api/auth. La operación exige HTTPS, origen admitido y encabezado `X-CMMC-CSRF`. El JWT se valida por firma, emisor, audiencia, vigencia y estado persistido de la sesión. La renovación rota el token y detectar reutilización revoca la sesión. Comprobar permisos en el servidor y limitar la consulta antes de contar o exportar. [Sesiones](AUTHENTICATION.md) · [Auditoría](AUDIT.md)

Guardar por separado firma, certificado de protección y secreto de proxy en cada ambiente. Proteger las claves de Data Protection persistidas en PostgreSQL. Conservar temporalmente la clave pública previa en `Security__Jwt__PreviousCertificateBase64` en DER Base64 durante la rotación. No registrar credenciales, cookies, tokens, claves TOTP ni cuerpos sensibles. La consola JSON correlaciona eventos técnicos con auditoría por identificador. [Recuperación](ROLLBACK.md)


En Development se verificó la protección de sesiones tras reiniciar dos procesos locales sobre Neon y tras reemplazar un contenedor con PostgreSQL aislado. La rotación y revocación también se comprobaron contra esa base aislada. La repetición desde Vercel en dos revisiones, la inspección remota de logs y la recuperación de TOTP se registrarán con la [entrega](DEPLOYMENT.md).
