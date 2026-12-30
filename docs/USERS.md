# Administración de usuarios

Las cuentas se crean mediante el módulo Usuarios. El usuario administrador selecciona un responsable válido dentro de su rama, prepara una contraseña temporal y entrega esa credencial por un canal autorizado. El primer inicio exige cambiar la contraseña. El backend valida nombre de usuario, correo único, estado y alcance antes de escribir.

La tabla permite buscar y filtrar por estado. El detalle permite consultar el responsable, el último acceso, los roles y las concesiones individuales autorizadas. El correo es un dato de la cuenta y un identificador de ingreso. Editarlo revoca las sesiones del usuario. La desactivación revoca sus sesiones y preserva las relaciones y la auditoría.

El restablecimiento requiere `Users.ResetPassword` y que el usuario esté dentro del alcance administrativo del actor. La operación configura una contraseña temporal, termina las sesiones anteriores, desbloquea la cuenta cuando corresponde y obliga a cambiar la contraseña en el siguiente ingreso. El usuario autenticado puede cambiarla desde Mi seguridad y consultar o revocar sus sesiones desde Mis sesiones. [Autenticación](AUTHENTICATION.md) · [Autorización](AUTHORIZATION.md)


## Acceso temporal a Development

Las diez identidades de Neon usan los sufijos 01 y 02 por rol. Los dos árboles contienen un superadministrador, un administrador, un supervisor, un operador y una cuenta de consulta. Las claves independientes están cifradas para el usuario de Windows que las generó. Se exige cambio en el primer ingreso.

Desde la raíz del proyecto, en PowerShell 7 de ese perfil, enumerá las cuentas y elegí una. Marcá la casilla de la ventana para ver la clave temporal. Al perder el foco, vuelve a ocultarse. La salida normal del script es un objeto PSCredential. La clave provisional pierde vigencia al completar el cambio.

```powershell
Get-ChildItem "$env:LOCALAPPDATA\CMMC\Development" -Filter *0[12].dpapi -File | Select-Object -ExpandProperty BaseName
.\scripts\Get-DevCredential.ps1 -UserName consulta01 -ShowLocal
```

Cerrá la ventana y eliminá cualquier copia del portapapeles. Mantené estas credenciales fuera de los registros, capturas y controles de versiones. [Roles](AUTHORIZATION.md) · [Entorno](ENVIRONMENTS.md)
