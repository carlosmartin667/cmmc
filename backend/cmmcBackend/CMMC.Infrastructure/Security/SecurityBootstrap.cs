using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CMMC.Infrastructure.Security;

public sealed class SecurityBootstrap(CmmcDbContext db, RoleManager<CmmcRole> roles, UserManager<CmmcUser> users,
    SecurityWrite writes, IAuditService audit, IConfiguration configuration, TimeProvider clock)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        await using var transaction = await writes.BeginAsync(ct);
        var existing = await db.Permissions.Select(x => x.Code).ToArrayAsync(ct);
        db.Permissions.AddRange(PermissionCatalog.All.Except(existing, StringComparer.Ordinal).Select(x => new Permission { Code = x }));
        foreach (var definition in Definitions())
        {
            if (await roles.RoleExistsAsync(definition.Code)) continue;
            var role = new CmmcRole
            {
                Id = Guid.NewGuid(),
                Name = definition.Code,
                DisplayName = definition.Label,
                Level = definition.Level,
                IsSystemRole = true,
            };
            IdentityService.DemandIdentity(await roles.CreateAsync(role));
            db.RolePermissions.AddRange(definition.Permissions.Select(x => new RolePermission { RoleId = role.Id, PermissionCode = x }));
        }

        var members = await users.GetUsersInRoleAsync(BuiltInRoles.SuperAdmin);
        if (members.Count == 0)
        {
            var settings = configuration.GetSection("Security:Bootstrap");
            var userName = settings["UserName"];
            var email = settings["Email"];
            var password = settings["Password"];
            if (string.IsNullOrWhiteSpace(userName) || userName.Contains('@') || string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                throw new InvalidOperationException("Configure the bootstrap username, email and a unique password outside Git.");
            }

            var initial = new CmmcUser
            {
                Id = Guid.NewGuid(),
                UserName = userName,
                Email = email,
                FirstName = "Administración",
                LastName = "CMMC",
                MustChangePassword = true,
                CreatedAtUtc = clock.GetUtcNow(),
            };
            IdentityService.DemandIdentity(await users.CreateAsync(initial, password));
            IdentityService.DemandIdentity(await users.AddToRoleAsync(initial, BuiltInRoles.SuperAdmin));
            await audit.RecordAsync(new("Administration", "Users", "Bootstrapped", 201, initial.Id), ct);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static RoleDefinition[] Definitions()
    {
        var own = BuiltInRoles.Own;
        string[] hierarchy = [PermissionCatalog.UsersRead, PermissionCatalog.RolesRead, PermissionCatalog.AuditReadHierarchy,
            PermissionCatalog.SessionsReadHierarchy, PermissionCatalog.SessionsRevokeHierarchy];
        string[] manage = [PermissionCatalog.UsersCreate, PermissionCatalog.UsersUpdate, PermissionCatalog.UsersActivate,
            PermissionCatalog.UsersDeactivate, PermissionCatalog.UsersAssignRoles, PermissionCatalog.UsersResetPassword,
            PermissionCatalog.UsersManageHierarchy, PermissionCatalog.RolesCreate, PermissionCatalog.RolesUpdate,
            PermissionCatalog.RolesActivate, PermissionCatalog.RolesDeactivate, PermissionCatalog.RolesAssignPermissions,
            PermissionCatalog.AuditExport, PermissionCatalog.SettingsRead];
        return [
            new(BuiltInRoles.SuperAdmin, "Superadministrador", 1, PermissionCatalog.All),
            new("ADMIN", "Administrador", 2, [.. own, .. hierarchy, .. manage]),
            new("SUPERVISOR", "Supervisor", 3, [.. own, .. hierarchy]),
            new("OPERATOR", "Operador", 4, own),
            new("VIEWER", "Consulta", 5, own),
        ];
    }

    private sealed record RoleDefinition(string Code, string Label, int Level, IReadOnlyList<string> Permissions);
}
