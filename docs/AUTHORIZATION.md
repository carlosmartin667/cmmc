# Autorización y permisos

Las políticas de ASP.NET Core consultan permisos y roles activos por solicitud. El cliente usa los permisos del perfil para mostrar navegación y acciones. Los roles, su nivel, el alcance jerárquico y el estado de la cuenta se validan en el backend. Un usuario puede tener varios roles y concesiones individuales. Se unen los permisos expresamente asignados y el rol activo de menor número determina su nivel.

| Nivel | Código | Alcance inicial |
|---|---|---|
| 1 | `SUPER_ADMIN` | Administración y auditoría global, incluso de otros superadministradores |
| 2 | `ADMIN` | Gestión de usuarios y roles de menor autoridad en su rama, auditoría de rama y exportación autorizada |
| 3 | `SUPERVISOR` | Consulta de subordinados, sesiones y auditoría de su rama |
| 4 | `OPERATOR` | Acceso propio a sesiones y actividad, y consulta del estado |
| 5 | `VIEWER` | Acceso propio a sesiones y actividad, y consulta del estado |

El catálogo central reside en `CMMC.Domain/Security/PermissionCatalog.cs`. Los 27 permisos iniciales se agrupan por prefijo.

| Prefijo | Acciones |
|---|---|
| Users | Read, Create, Update, Activate, Deactivate, AssignRoles, ResetPassword, ManageHierarchy |
| Roles | Read, Create, Update, Activate, Deactivate, AssignPermissions |
| Audit | ReadOwn, ReadHierarchy, ReadAll, Export |
| Sessions | ReadOwn, RevokeOwn, ReadHierarchy, RevokeHierarchy, ReadAll, RevokeAll |
| Settings | Read, Manage |
| SystemStatus | Read |

La edición de un rol requiere autoridad sobre el rol y sus miembros. Las concesiones requieren que el actor posea el permiso que administra. La asignación de roles comprueba la autoridad del actor, los permisos y la validez de la jerarquía resultante. Todo cambio de acceso propio se rechaza en las rutas administrativas. El rol `SUPER_ADMIN` es esencial y siempre debe quedar al menos una cuenta activa con ese rol. Las reglas de alcance de cada módulo se aplican a la consulta SQL antes de la paginación, los conteos o la exportación. [Jerarquía](HIERARCHY.md) · [Auditoría](AUDIT.md)

El restablecimiento administrativo usa `Users.ResetPassword` y el mismo control de alcance de escritura que las demás operaciones sobre usuarios. Un administrador de rama requiere un subordinado de menor autoridad. Se mantiene el alcance global del superadministrador y la restricción sobre su propia cuenta. [Administración de usuarios](USERS.md)
