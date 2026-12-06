# Jerarquía organizacional

`AspNetUsers.ManagerUserId` enlaza una cuenta con su responsable. El responsable debe tener mayor autoridad que la cuenta subordinada. La relación admite varias capas y prohíbe autorreferencias y ciclos. Las escrituras de seguridad se serializan mediante un bloqueo de aplicación de SQL Server asociado a la transacción.

```mermaid
flowchart TD
  S[Superadministrador] --> A[Administrador A]
  S --> B[Administrador B]
  A --> SA[Supervisor A]
  B --> SB[Supervisor B]
  SA --> O[Operador]
  SB --> V[Consulta]
```

El backend comprueba que el objetivo sea un descendiente y tenga menor autoridad, incluso con múltiples roles. Los administradores pueden reasignar responsables y conservan el alcance de su propia rama, salvo una concesión global explícita donde el módulo la contempla. La vista organizacional expone la cadena de responsables con identificación mínima y los descendientes autorizados. Al mover una cuenta, la actividad anterior queda accesible para un responsable solo si estaba autorizado cuando ocurrió el evento y sigue en su rama vigente. [Autorización](AUTHORIZATION.md) · [Auditoría](AUDIT.md)
