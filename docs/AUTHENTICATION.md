# Autenticación y sesiones

CMMC usa ASP.NET Core Identity para credenciales, bloqueo de cuenta, confirmación de correo y TOTP. Para esta aplicación local de primera parte, la API emite JWT mediante Microsoft IdentityModel y los valida con JWT Bearer. La emisión local carece de descubrimiento, delegación, consentimiento y flujos OAuth 2.0 u OpenID Connect. Una integración externa exige un proveedor compatible y una decisión de arquitectura propia. [JWT Bearer en ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication) · [API de Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization)

El access token dura 15 minutos por defecto. Usa RS256 con certificado RSA de al menos 3072 bits, `kid`, emisor, audiencia, vigencia, `jti`, `sub` y `sid`. El almacén de certificados del usuario de Windows conserva la clave privada de firma. Para rotar, configurá el nuevo thumbprint activo y el thumbprint previo para validación durante la vigencia de los tokens ya emitidos. Retirá la clave anterior al finalizar esa ventana. En cada solicitud, la API consulta el estado de la cuenta, la sesión y el sello de seguridad.

El refresh token usa 32 bytes aleatorios y guarda solo el SHA-256 en SQL. Viaja por cookie `HttpOnly`, `Secure`, `SameSite=Strict`, restringida a `/api/auth`. La renovación consume el token anterior e inserta el siguiente en una transacción. La reutilización de un token consumido revoca su sesión. Las operaciones con cookie exigen un origen HTTPS permitido y `X-CMMC-CSRF: 1`. El navegador conserva el JWT en memoria, coordina renovaciones concurrentes y deja vacías las respuestas privadas en SSR. [Prevención de CSRF de OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Cross-Site_Request_Forgery_Prevention_Cheat_Sheet.html) · [Interceptores de Angular](https://angular.dev/guide/http/interceptors)

| Política | Valor inicial |
|---|---|
| Vigencia del JWT | 15 minutos |
| Inactividad | 30 minutos |
| Sesión normal | 8 horas |
| Recordar sesión | 7 días |
| Bloqueo | 5 fallos, 15 minutos |
| Contraseña | 12 caracteres como mínimo |
| Challenge de TOTP | 5 minutos |

El cambio y el restablecimiento de contraseña, los cambios de TOTP, el bloqueo y la desactivación revocan sesiones. El cierre se ejecuta en el servidor. La API guarda las claves TOTP y códigos de recuperación administrados por Identity mediante ASP.NET Core Data Protection. Las claves de Data Protection deben conservarse con las credenciales de la identidad que ejecuta el servicio.

## Inicialización y primer acceso

Aplicá la migración revisada después de respaldar la base. Pasá `Security:Bootstrap:UserName`, `Security:Bootstrap:Email` y `Security:Bootstrap:Password` mediante secretos de desarrollo o variables de entorno del proceso. Usá una contraseña aleatoria y un correo autorizado. Desde el directorio de la solución, ejecutá `dotnet run --project CMMC.API -- --seed-security`. Repetir la operación conserva cuentas, contraseñas y concesiones existentes. Quitá la contraseña del mecanismo temporal de configuración luego de inicializar.

En el entorno preparado, la cuenta inicial es `cmmc-admin`. La credencial de un solo usuario está cifrada con DPAPI en `%USERPROFILE%\CMMC-local\superadministrador.inicial.clixml`. Abrila con `Import-Clixml` bajo el mismo usuario de Windows. Ingresá por la pantalla HTTPS local y completá el cambio obligatorio antes de utilizar el panel. El correo inicial de desarrollo usa un dominio reservado y requiere actualizarse a una dirección autorizada para recibir confirmaciones.

En una PowerShell local, podés copiar la contraseña temporal sin imprimirla.

```powershell
$credential = Import-Clixml "$env:USERPROFILE/CMMC-local/superadministrador.inicial.clixml"
Set-Clipboard -Value $credential.GetNetworkCredential().Password
```

Pegala en el formulario HTTPS y limpiá el portapapeles con `Set-Clipboard -Value ''`. Tras cambiarla, la credencial inicial deja de servir para ingresar. [Pantalla de ingreso](https://localhost:4000/ingresar)

## Correo transaccional

En desarrollo, CMMC usa `smtp.gmail.com:587` con STARTTLS obligatorio y el nombre de remitente **CMMC**. La cuenta autorizada se usa como remitente y usuario SMTP. Google requiere habilitar la verificación en dos pasos para usar una contraseña de aplicación. [Gmail SMTP](https://developers.google.com/workspace/gmail/imap/imap-smtp) · [Contraseñas de aplicación de Google](https://support.google.com/accounts/answer/185833)

Ejecutá este comando en PowerShell para cargar la cuenta Gmail del remitente, su contraseña de aplicación con escritura oculta y la dirección destinataria de prueba.

```powershell
& 'C:\developer\cmmc\scripts\Configure-CmmcGmail.ps1'
```

El comando guarda los valores en User Secrets de `CMMC.API`. Reiniciá la API después de configurarlos. `Security:Mail:TestRecipient` identifica un buzón de prueba. La entrega normal se dirige a la dirección de cada cuenta. `Security:Mail:FrontendOrigin` contiene el origen HTTPS de la aplicación local. Para otro relay SMTP, conservá las claves `Security:Mail` y configurá el host, puerto, remitente y credenciales correspondientes. `IEmailTransport` permite sustituir el adaptador.

CMMC genera mensajes de confirmación, recuperación, bienvenida tras confirmar, cambio de contraseña y cambios de seguridad relacionados con segundo factor, estado de cuenta o cambio de correo. El aviso de cambio de correo se envía a la dirección anterior si estaba verificada. Cada mensaje incluye HTML adaptable y texto plano. Los enlaces de confirmación y recuperación llevan el token en el fragmento de URL y vencen a los 30 minutos. Un restablecimiento exitoso invalida el token de recuperación.

La recuperación mantiene una respuesta genérica. La confirmación solicitada desde el perfil devuelve indisponibilidad si la configuración falta o la cola está llena. El procesamiento usa una cola en memoria de 64 entradas con vencimiento de cinco minutos. Un reinicio descarta los mensajes pendientes. Los estados temporales SMTP 421, 450, 451, 452 y 454 permiten hasta tres intentos totales. Un error de red o un tiempo de espera puede dejar el resultado indeterminado y se registra sin reintentar.

La auditoría `Accepted` acredita la aceptación del mensaje por el relay SMTP. Verificá la recepción efectiva observando el mensaje en el buzón destinatario, incluidas las carpetas de correo no deseado. Para una prueba completa, abrí desde ese buzón los dos enlaces y verificá la confirmación y el ingreso con la contraseña nueva. [Auditoría](AUDIT.md)

## Segundo factor

Generá la clave TOTP desde Mi seguridad y añadila en una aplicación autenticadora. Verificá el código para activar el segundo factor. Conservá los códigos de recuperación fuera de CMMC. Cada código se consume una vez. Activar, desactivar o renovar los códigos cierra las sesiones activas.
