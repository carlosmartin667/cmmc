namespace CMMC.Domain.Security;

public static class PermissionCatalog
{
    public const string UsersRead = "Users.Read";
    public const string UsersCreate = "Users.Create";
    public const string UsersUpdate = "Users.Update";
    public const string UsersActivate = "Users.Activate";
    public const string UsersDeactivate = "Users.Deactivate";
    public const string UsersAssignRoles = "Users.AssignRoles";
    public const string UsersResetPassword = "Users.ResetPassword";
    public const string UsersManageHierarchy = "Users.ManageHierarchy";
    public const string RolesRead = "Roles.Read";
    public const string RolesCreate = "Roles.Create";
    public const string RolesUpdate = "Roles.Update";
    public const string RolesActivate = "Roles.Activate";
    public const string RolesDeactivate = "Roles.Deactivate";
    public const string RolesAssignPermissions = "Roles.AssignPermissions";
    public const string AuditReadOwn = "Audit.ReadOwn";
    public const string AuditReadHierarchy = "Audit.ReadHierarchy";
    public const string AuditReadAll = "Audit.ReadAll";
    public const string AuditExport = "Audit.Export";
    public const string SessionsReadOwn = "Sessions.ReadOwn";
    public const string SessionsRevokeOwn = "Sessions.RevokeOwn";
    public const string SessionsReadHierarchy = "Sessions.ReadHierarchy";
    public const string SessionsRevokeHierarchy = "Sessions.RevokeHierarchy";
    public const string SessionsReadAll = "Sessions.ReadAll";
    public const string SessionsRevokeAll = "Sessions.RevokeAll";
    public const string SettingsRead = "Settings.Read";
    public const string SettingsManage = "Settings.Manage";
    public const string SystemStatusRead = "SystemStatus.Read";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        UsersRead, UsersCreate, UsersUpdate, UsersActivate, UsersDeactivate, UsersAssignRoles,
        UsersResetPassword, UsersManageHierarchy, RolesRead, RolesCreate, RolesUpdate, RolesActivate,
        RolesDeactivate, RolesAssignPermissions, AuditReadOwn, AuditReadHierarchy, AuditReadAll, AuditExport,
        SessionsReadOwn, SessionsRevokeOwn, SessionsReadHierarchy, SessionsRevokeHierarchy,
        SessionsReadAll, SessionsRevokeAll, SettingsRead, SettingsManage, SystemStatusRead
    });
}

public static class BuiltInRoles
{
    public const string SuperAdmin = "SUPER_ADMIN";
    public const int DefaultLevel = 10000;

    public static IReadOnlyList<string> Own { get; } = Array.AsReadOnly(new[]
    {
        PermissionCatalog.AuditReadOwn, PermissionCatalog.SessionsReadOwn, PermissionCatalog.SessionsRevokeOwn,
        PermissionCatalog.SystemStatusRead
    });
}
