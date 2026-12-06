# Administración de usuarios

Las cuentas se crean mediante el módulo Usuarios. El usuario administrador selecciona un responsable válido dentro de su rama, prepara una contraseña temporal y entrega esa credencial por un canal autorizado. El primer inicio exige cambiar la contraseña. El backend valida nombre de usuario, correo único, estado y alcance antes de escribir.

La tabla permite buscar y filtrar por estado. El detalle permite consultar el responsable, el último acceso, los roles y las concesiones individuales autorizadas. La edición del correo reinicia su confirmación y revoca las sesiones del usuario. La desactivación revoca sus sesiones y preserva las relaciones y la auditoría.

El restablecimiento administrativo configura una nueva contraseña temporal, termina sesiones y desbloquea la cuenta cuando corresponde. El usuario puede cambiar la contraseña desde Mi seguridad y consultar o revocar sus sesiones desde Mis sesiones. Administra la visibilidad de usuarios, sesiones y actividad con permisos independientes. [Autenticación](AUTHENTICATION.md) · [Autorización](AUTHORIZATION.md)
