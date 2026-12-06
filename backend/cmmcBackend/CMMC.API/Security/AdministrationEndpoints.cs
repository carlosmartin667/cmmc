using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.Security;

namespace CMMC.API.Security;

internal static class AdministrationEndpoints
{
    public static void MapCmmcAdministration(this WebApplication app)
    {
        MapUsers(app.MapGroup("/api/users").WithTags("Usuarios"));
        MapRoles(app.MapGroup("/api/roles").WithTags("Roles"));
        app.MapGet("/api/permissions", () => PermissionCatalog.All)
            .Secure("Roles", "Catalog", PermissionCatalog.RolesRead).WithTags("Roles");
        MapSessions(app);
        MapAudit(app.MapGroup("/api/audit").WithTags("Auditoría"));

        app.MapGet("/api/settings", async (HttpContext http, SettingsService settings, CancellationToken ct)
            => new OrganizationNameRequest(await settings.GetAsync(http.User.UserId(), ct)))
            .Secure("Settings", "Read", PermissionCatalog.SettingsRead).WithTags("Configuración");
        app.MapPut("/api/settings", async (OrganizationNameRequest input, HttpContext http, SettingsService settings, CancellationToken ct) =>
        {
            await settings.SetAsync(http.User.UserId(), input.Name, ct);
            return Results.NoContent();
        }).Secure("Settings", "Manage", PermissionCatalog.SettingsManage).WithTags("Configuración");
    }

    private static void MapUsers(RouteGroupBuilder users)
    {
        users.MapGet("", (HttpContext http, UserAdministration service, CancellationToken ct,
            string? search = null, bool? active = null, int offset = 0, int limit = 25)
            => service.ListAsync(http.User.UserId(), search, active, offset, limit, ct))
            .Secure("Users", "List", PermissionCatalog.UsersRead);
        users.MapGet("/{id:guid}", (Guid id, HttpContext http, UserAdministration service, CancellationToken ct)
            => service.GetAsync(http.User.UserId(), id, ct)).Secure("Users", "Read", PermissionCatalog.UsersRead);
        users.MapPost("", async (CreateUserRequest input, HttpContext http, UserAdministration service, CancellationToken ct) =>
        {
            var id = await service.CreateAsync(http.User.UserId(), input, ct);
            return Results.Created($"/api/users/{id:D}", new { id });
        }).Secure("Users", "Create", PermissionCatalog.UsersCreate);
        users.MapPut("/{id:guid}", async (Guid id, UpdateUserRequest input, HttpContext http, UserAdministration service, CancellationToken ct) =>
        {
            await service.UpdateAsync(http.User.UserId(), id, input, ct);
            return Results.NoContent();
        }).Secure("Users", "Update", PermissionCatalog.UsersUpdate);
        users.MapPatch("/{id:guid}/status", async (Guid id, UserStatusRequest input, HttpContext http, UserAdministration service, CancellationToken ct) =>
        {
            await service.SetStatusAsync(http.User.UserId(), id, input.Active, ct);
            return Results.NoContent();
        }).Secure("Users", "Status");
        users.MapPut("/{id:guid}/roles", async (Guid id, AssignRolesRequest input, HttpContext http, UserAdministration service, CancellationToken ct) =>
        {
            await service.AssignRolesAsync(http.User.UserId(), id, input.RoleIds, ct);
            return Results.NoContent();
        }).Secure("Users", "AssignRoles", PermissionCatalog.UsersAssignRoles);
        users.MapGet("/{id:guid}/permissions", (Guid id, HttpContext http, UserAdministration service, CancellationToken ct)
            => service.PermissionsAsync(http.User.UserId(), id, ct)).Secure("Users", "ReadPermissions", PermissionCatalog.UsersRead);
        users.MapPut("/{id:guid}/permissions", async (Guid id, UserPermissionRequest input, HttpContext http, UserAdministration service, CancellationToken ct) =>
        {
            await service.AssignPermissionAsync(http.User.UserId(), id, input, ct);
            return Results.NoContent();
        }).Secure("Users", "AssignPermission", PermissionCatalog.RolesAssignPermissions);
        users.MapPut("/{id:guid}/manager", async (Guid id, AssignManagerRequest input, HttpContext http, UserAdministration service, CancellationToken ct) =>
        {
            await service.AssignManagerAsync(http.User.UserId(), id, input.ManagerUserId, ct);
            return Results.NoContent();
        }).Secure("Hierarchy", "AssignManager", PermissionCatalog.UsersManageHierarchy);
        users.MapGet("/hierarchy", (HttpContext http, UserAdministration service, CancellationToken ct)
            => service.HierarchyAsync(http.User.UserId(), http.User.UserId(), false, ct)).Secure("Hierarchy", "Read", PermissionCatalog.UsersRead);
        users.MapGet("/{id:guid}/subordinates", (Guid id, HttpContext http, UserAdministration service, CancellationToken ct, bool direct = false)
            => service.HierarchyAsync(http.User.UserId(), id, direct, ct)).Secure("Hierarchy", "Subordinates", PermissionCatalog.UsersRead);
        users.MapPost("/{id:guid}/reset-password", async (Guid id, AdminPasswordRequest input, HttpContext http, UserAdministration service, CancellationToken ct) =>
        {
            await service.ResetAsync(http.User.UserId(), id, input.Password, ct);
            return Results.NoContent();
        }).Secure("Users", "ResetPassword", PermissionCatalog.UsersResetPassword);
    }

    private static void MapRoles(RouteGroupBuilder roles)
    {
        roles.MapGet("", (HttpContext http, RoleAdministration service, CancellationToken ct, int offset = 0, int limit = 25)
            => service.ListAsync(http.User.UserId(), offset, limit, ct)).Secure("Roles", "List", PermissionCatalog.RolesRead);
        roles.MapGet("/{id:guid}", (Guid id, HttpContext http, RoleAdministration service, CancellationToken ct)
            => service.GetAsync(http.User.UserId(), id, ct)).Secure("Roles", "Read", PermissionCatalog.RolesRead);
        roles.MapGet("/{id:guid}/members", (Guid id, HttpContext http, RoleAdministration service, CancellationToken ct, int offset = 0, int limit = 25)
            => service.MembersAsync(http.User.UserId(), id, offset, limit, ct)).Secure("Roles", "Members", PermissionCatalog.RolesRead);
        roles.MapPost("", async (WriteRoleRequest input, HttpContext http, RoleAdministration service, CancellationToken ct) =>
        {
            var id = await service.CreateAsync(http.User.UserId(), input, ct);
            return Results.Created($"/api/roles/{id:D}", new { id });
        }).Secure("Roles", "Create", PermissionCatalog.RolesCreate);
        roles.MapPut("/{id:guid}", async (Guid id, WriteRoleRequest input, HttpContext http, RoleAdministration service, CancellationToken ct) =>
        {
            await service.UpdateAsync(http.User.UserId(), id, input, ct);
            return Results.NoContent();
        }).Secure("Roles", "Update", PermissionCatalog.RolesUpdate);
        roles.MapPatch("/{id:guid}/status", async (Guid id, UserStatusRequest input, HttpContext http, RoleAdministration service, CancellationToken ct) =>
        {
            await service.SetStatusAsync(http.User.UserId(), id, input.Active, ct);
            return Results.NoContent();
        }).Secure("Roles", "Status");
        roles.MapGet("/{id:guid}/permissions", (Guid id, HttpContext http, RoleAdministration service, CancellationToken ct)
            => service.PermissionsAsync(http.User.UserId(), id, ct)).Secure("Roles", "Permissions", PermissionCatalog.RolesRead);
        roles.MapGet("/{id:guid}/history", async (Guid id, HttpContext http, RoleAdministration roles, AuditReader reader, CancellationToken ct) =>
        {
            var actor = http.User.UserId();
            await roles.GetAsync(actor, id, ct);
            return await reader.ListAsync(actor, new(null, null, "Roles", null, null, null, null, null, EntityId: id), ct);
        }).Secure("Roles", "History", PermissionCatalog.RolesRead);
        roles.MapPut("/{id:guid}/permissions", async (Guid id, AssignPermissionsRequest input, HttpContext http, RoleAdministration service, CancellationToken ct) =>
        {
            await service.AssignPermissionsAsync(http.User.UserId(), id, input.Permissions, ct);
            return Results.NoContent();
        }).Secure("Roles", "AssignPermissions", PermissionCatalog.RolesAssignPermissions);
    }

    private static void MapSessions(WebApplication app)
    {
        var sessions = app.MapGroup("/api/sessions").WithTags("Sesiones");
        sessions.MapGet("", (HttpContext http, SessionService service, CancellationToken ct, int offset = 0, int limit = 25)
            => service.ListAsync(http.User.UserId(), http.User.SessionId(), http.User.UserId(), offset, limit, ct))
            .Secure("Sessions", "List", PermissionCatalog.SessionsReadOwn);
        app.MapGet("/api/users/{id:guid}/sessions", (Guid id, HttpContext http, SessionService service, CancellationToken ct, int offset = 0, int limit = 25)
            => service.ListAsync(http.User.UserId(), http.User.SessionId(), id, offset, limit, ct)).Secure("Sessions", "UserSessions").WithTags("Sesiones");
        sessions.MapDelete("/{id:guid}", async (Guid id, HttpContext http, SessionService service, CancellationToken ct) =>
        {
            await service.RevokeAsync(http.User.UserId(), id, ct);
            return Results.NoContent();
        }).Secure("Sessions", "Revoke");
    }

    private static void MapAudit(RouteGroupBuilder audit)
    {
        audit.MapGet("", async ([AsParameters] AuditFilters filter, HttpContext http, AuditReader reader, IAuditService log, CancellationToken ct) =>
        {
            var result = await reader.ListAsync(http.User.UserId(), filter.ToQuery(), ct);
            await log.RecordAsync(new("Access", "Audit", "List", 200), ct);
            return result;
        }).Secure("Audit", "List");
        audit.MapGet("/{id:long}", async (long id, HttpContext http, AuditReader reader, IAuditService log, CancellationToken ct) =>
        {
            var row = await reader.FindAsync(http.User.UserId(), id, ct);
            if (row is null) return Results.NotFound();
            await log.RecordAsync(new("Access", "Audit", "Read", 200, row.ActorUserId), ct);
            return Results.Ok(row);
        }).Produces<AuditEntry>().Secure("Audit", "Read");
        audit.MapGet("/me", async ([AsParameters] AuditFilters filter, HttpContext http, AuditReader reader, IAuditService log, CancellationToken ct) =>
        {
            var id = http.User.UserId();
            var result = await reader.ListAsync(id, filter.ToQuery() with { UserId = id }, ct);
            await log.RecordAsync(new("Access", "Audit", "Own", 200, id), ct);
            return result;
        }).Secure("Audit", "Own", PermissionCatalog.AuditReadOwn);
        audit.MapGet("/users/{id:guid}", async (Guid id, [AsParameters] AuditFilters filter, HttpContext http, AuditReader reader, IAuditService log, CancellationToken ct) =>
        {
            var result = await reader.ListAsync(http.User.UserId(), filter.ToQuery() with { UserId = id }, ct);
            await log.RecordAsync(new("Access", "Audit", "UserHistory", 200), ct);
            return result;
        }).Secure("Audit", "UserHistory");
        audit.MapGet("/statistics", async (HttpContext http, [AsParameters] AuditFilters filter, AuditReader reader, IAuditService log, CancellationToken ct) =>
        {
            var result = await reader.StatisticsAsync(http.User.UserId(), filter.ToQuery(), ct);
            await log.RecordAsync(new("Access", "Audit", "Statistics", 200), ct);
            return result;
        }).Secure("Audit", "Statistics");
        audit.MapGet("/export", async (HttpContext http, [AsParameters] AuditFilters filter, AuditReader reader, IAuditService log, CancellationToken ct) =>
        {
            var rows = await reader.ExportAsync(http.User.UserId(), filter.ToQuery(), ct);
            await log.RecordAsync(new("Access", "Audit", "Export", 200), ct);
            return Results.File(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(rows, System.Text.Json.JsonSerializerOptions.Web),
                "application/json", "cmmc-audit.json");
        }).Secure("Audit", "Export", PermissionCatalog.AuditExport);
    }

    private static RouteHandlerBuilder Secure(this RouteHandlerBuilder route, string module, string action, string permission = RequestSecurity.ActiveAccount) =>
        route.RequireAuthorization(permission).WithMetadata(new SecurityEndpoint(module, action));

    internal sealed class AuditFilters
    {
        public Guid? UserId { get; init; }
        public string? Role { get; init; }
        public string? Module { get; init; }
        public string? Action { get; init; }
        public string? Result { get; init; }
        public DateTimeOffset? From { get; init; }
        public DateTimeOffset? To { get; init; }
        public string? Search { get; init; }
        public bool? Ascending { get; init; }
        public int? Offset { get; init; }
        public int? Limit { get; init; }

        public AuditQuery ToQuery() => new(UserId, Role, Module, Action, Result, From, To, Search, Ascending ?? false, Offset ?? 0, Limit ?? 25);
    }
}
