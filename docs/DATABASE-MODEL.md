# Modelo SQL de seguridad

En PostgreSQL, `20261229165022_InitialPostgres` agrega al modelo común el anillo cifrado de Data Protection en `DataProtectionKeys` y el contador por cliente y minuto en `AuthWindow`. En PostgreSQL 17 temporal se verificaron 19 tablas contando `__EFMigrationsHistory`, 42 índices y 20 claves foráneas. La jerarquía usa la autorreferencia de usuarios. La auditoría conserva eventos y audiencias por separado. [Diferencias de tipos y restricciones](MULTI-DATABASE.md)

## SQL Server local

`CmmcDbContext` extiende el contexto de Identity con claves `Guid`. La migración `20261206011148_IdentityAndSecurity` quedó registrada en `cmmcDB`. La inspección posterior confirmó 17 tablas, 17 claves primarias, 20 claves foráneas habilitadas y 39 índices.

| Tablas | Modelo |
|---|---|
| `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` | Identity, metadatos de usuario, roles, bloqueos y segundo factor |
| `Permissions`, `RolePermissions`, `UserPermissions` | Catálogo, concesiones por rol y concesiones individuales |
| `UserSessions`, `RefreshTokens`, `LoginChallenges` | Sesiones, tokens de renovación y desafíos de TOTP |
| `AuditLogs`, `AuditAudiences` | Eventos y responsables autorizados en la fecha del evento |
| `SystemSettings` | Configuración funcional |
| `__EFMigrationsHistory` | Historial de migraciones EF Core |

El modelo mantiene índices únicos filtrados de usuario y correo normalizados. El responsable, el creador y el último editor referencian al usuario. Las relaciones históricas de auditoría, sesión y jerarquía restringen la eliminación. Identity conserva sus mecanismos de sello de seguridad y concurrencia. La clave de refresh token es un hash y las fechas de seguridad se guardan en UTC. Los códigos de permiso se relacionan con sus asignaciones mediante claves compuestas.

`Email`, `NormalizedEmail`, `EmailConfirmed` y `EmailIndex` pertenecen a Identity. El correo normalizado sigue respaldando la unicidad y el ingreso. El retiro de la confirmación conserva el campo estándar `EmailConfirmed` y los registros existentes.

Las migraciones se generan con EF Core y se revisan como SQL idempotente. El backup anterior a la migración se verificó mediante `RESTORE VERIFYONLY ... WITH CHECKSUM`. El arranque ordinario de la API deja la migración y la inicialización como operaciones explícitas. [Base de datos](DATABASE.md) · [Autenticación](AUTHENTICATION.md)
