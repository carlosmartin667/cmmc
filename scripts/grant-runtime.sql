-- Ejecutar con el propietario del esquema tras las migraciones.
-- El rol cmmc_api se crea por separado para no incorporar una contraseña al script.
BEGIN;
DO $check$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_roles r
        WHERE r.rolname = 'cmmc_api' AND r.rolcanlogin
          AND NOT (r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls)
          AND NOT EXISTS (SELECT 1 FROM pg_auth_members m WHERE m.member = r.oid)
    ) OR has_schema_privilege('cmmc_api', 'public', 'CREATE')
      OR has_database_privilege('cmmc_api', current_database(), 'CREATE') THEN
        RAISE EXCEPTION 'Se requiere un rol de ejecución sin privilegios administrativos ni membresías.';
    END IF;
END $check$;
GRANT USAGE ON SCHEMA public TO cmmc_api;
GRANT SELECT ON public."__EFMigrationsHistory" TO cmmc_api;
GRANT SELECT, INSERT ON public."AuditLogs", public."AuditAudiences",
    public."DataProtectionKeys", public."Permissions" TO cmmc_api;
GRANT SELECT, INSERT, UPDATE ON public."AspNetRoles", public."AspNetUsers",
    public."UserSessions", public."RefreshTokens", public."SystemSettings" TO cmmc_api;
GRANT SELECT, INSERT, UPDATE, DELETE ON public."AspNetUserTokens", public."AspNetUserRoles",
    public."RolePermissions", public."UserPermissions", public."LoginChallenges",
    public."AuthWindow" TO cmmc_api;
GRANT SELECT ON public."AspNetRoleClaims", public."AspNetUserClaims",
    public."AspNetUserLogins" TO cmmc_api;
GRANT USAGE ON SEQUENCE public."AuditLogs_Id_seq", public."DataProtectionKeys_Id_seq" TO cmmc_api;
COMMIT;
