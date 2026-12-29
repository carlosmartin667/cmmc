# Administración de usuarios

Las cuentas se crean mediante el módulo Usuarios. El usuario administrador selecciona un responsable válido dentro de su rama, prepara una contraseña temporal y entrega esa credencial por un canal autorizado. El primer inicio exige cambiar la contraseña. El backend valida nombre de usuario, correo único, estado y alcance antes de escribir.

La tabla permite buscar y filtrar por estado. El detalle permite consultar el responsable, el último acceso, los roles y las concesiones individuales autorizadas. El correo es un dato de la cuenta y un identificador de ingreso. Editarlo revoca las sesiones del usuario. La desactivación revoca sus sesiones y preserva las relaciones y la auditoría.

El restablecimiento requiere `Users.ResetPassword` y que el usuario esté dentro del alcance administrativo del actor. La operación configura una contraseña temporal, termina las sesiones anteriores, desbloquea la cuenta cuando corresponde y obliga a cambiar la contraseña en el siguiente ingreso. El usuario autenticado puede cambiarla desde Mi seguridad y consultar o revocar sus sesiones desde Mis sesiones. [Autenticación](AUTHENTICATION.md) · [Autorización](AUTHORIZATION.md)
