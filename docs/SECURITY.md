# Seguridad de los ambientes

La API mantiene Identity, JWT RS256, TOTP y autorización dinámica. No hay registro público ni servicio de correo. Swagger y OpenAPI se habilitan únicamente en Development local sin rama de despliegue. En la nube se usa el entorno ASP.NET Core Production incluso para las dos vistas previas.

La función de `/api` acepta destinos HTTPS de Vercel establecidos por el despliegue. Verifica rama y entorno, reemplaza los encabezados internos de proxy y cliente y permite solo la cookie de renovación en rutas de autenticación. Se debe verificar que la plataforma sobrescriba la IP de origen. La API requiere el secreto compartido antes de confiar en esa IP o en el esquema HTTPS. Las comprobaciones de salud no incluyen datos de usuario.

La cookie `__Secure-CmmcRefresh` usa Secure, HttpOnly, SameSite Strict y ruta /api/auth. La operación exige HTTPS, origen admitido y encabezado `X-CMMC-CSRF`. El JWT se valida por firma, emisor, audiencia, vigencia y estado persistido de la sesión. La renovación rota el token y detectar reutilización revoca la sesión. Comprobar permisos en el servidor y limitar la consulta antes de contar o exportar. [Sesiones](AUTHENTICATION.md) · [Auditoría](AUDIT.md)

Guardar por separado firma, certificado de protección y secreto de proxy en cada ambiente. Proteger las claves de Data Protection persistidas en PostgreSQL. Conservar temporalmente la clave pública previa en `Security__Jwt__PreviousCertificateBase64` en DER Base64 durante la rotación. No registrar credenciales, cookies, tokens, claves TOTP ni cuerpos sensibles. La consola JSON correlaciona eventos técnicos con auditoría por identificador. [Recuperación](ROLLBACK.md)
