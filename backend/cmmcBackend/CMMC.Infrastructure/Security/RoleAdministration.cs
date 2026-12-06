using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

public sealed class RoleAdministration(CmmcDbContext db, RoleManager<CmmcRole> roles, SecurityDirectory directory,
    SecurityWrite securityWrite, IAuditService audit)
{
    public async Task<Page<RoleSummary>> ListAsync(Guid actor, int offset, int limit, CancellationToken ct)
    {
        var scope = await directory.RequireAsync(actor, PermissionCatalog.RolesRead, ct);
        var rows = db.Roles.AsNoTracking().Where(x => scope.SuperAdmin || x.Level >= scope.Level);
        offset = Math.Max(offset, 0);
        limit = Math.Clamp(limit, 1, 100);
        var count = await rows.CountAsync(ct);
        var result = await rows.OrderBy(x => x.Level).ThenBy(x => x.Name).Skip(offset).Take(limit)
            .Select(x => new RoleSummary(x.Id, x.Name!, x.DisplayName, x.Level, x.IsActive, x.IsSystemRole)).ToArrayAsync(ct);
        await audit.RecordAsync(new("Access", "Roles", "List", 200), ct);
        return new(result, count, offset, limit);
    }

    public async Task<RoleSummary> GetAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var role = await ReadableAsync(actor, id, ct);
        await RecordAsync(role, "Read", 200, null, null, ct);
        return new(role.Id, role.Name!, role.DisplayName, role.Level, role.IsActive, role.IsSystemRole);
    }

    public async Task<Guid[]> MembersAsync(Guid actor, Guid id, int offset, int limit, CancellationToken ct)
    {
        var role = await ReadableAsync(actor, id, ct);
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersRead, ct);
        var visible = await directory.VisibleAsync(access, true, access.SuperAdmin, true, ct);
        var rows = db.UserRoles.Where(x => x.RoleId == id);
        if (visible is not null) rows = rows.Where(x => visible.Contains(x.UserId));
        var result = await rows
            .OrderBy(x => x.UserId).Skip(Math.Max(0, offset)).Take(Math.Clamp(limit, 1, 100))
            .Select(x => x.UserId).ToArrayAsync(ct);
        await RecordAsync(role, "MembersRead", 200, null, null, ct);
        return result;
    }

    public async Task<string[]> PermissionsAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var role = await ReadableAsync(actor, id, ct);
        var codes = await db.RolePermissions.Where(x => x.RoleId == id).OrderBy(x => x.PermissionCode)
            .Select(x => x.PermissionCode).ToArrayAsync(ct);
        await RecordAsync(role, "PermissionsRead", 200, null, null, ct);
        return codes;
    }

    public async Task<Guid> CreateAsync(Guid actor, WriteRoleRequest request, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var scope = await directory.RequireAsync(actor, PermissionCatalog.RolesCreate, ct);
        DemandLevel(scope, request.Level);
        var role = new CmmcRole { Id = Guid.NewGuid(), Name = Code(request.Name), DisplayName = request.DisplayName.Trim(), Level = request.Level };
        IdentityService.DemandIdentity(await roles.CreateAsync(role));
        await RecordAsync(role, "Created", 201, null, new(Active: true, Level: role.Level), ct);
        await transaction.CommitAsync(ct);
        return role.Id;
    }

    public async Task UpdateAsync(Guid actor, Guid id, WriteRoleRequest request, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var (role, scope) = await WritableAsync(actor, id, PermissionCatalog.RolesUpdate, ct);
        DemandLevel(scope, request.Level);
        if (role.IsSystemRole && (request.Level != role.Level || Code(request.Name) != role.Name))
        {
            throw new SecurityOperationException(409, "El código y nivel del rol del sistema son fijos.");
        }

        var previous = new AuditValues(Level: role.Level, RoleCodes: [role.Name!]);
        role.Name = Code(request.Name);
        role.DisplayName = request.DisplayName.Trim();
        role.Level = request.Level;
        IdentityService.DemandIdentity(await roles.UpdateAsync(role));
        await ValidateHierarchyAsync(ct);
        await RecordAsync(role, "Updated", 204, previous, new(Level: role.Level, RoleCodes: [role.Name!]), ct);
        await transaction.CommitAsync(ct);
    }

    public async Task SetStatusAsync(Guid actor, Guid id, bool active, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var (role, _) = await WritableAsync(actor, id, active ? PermissionCatalog.RolesActivate : PermissionCatalog.RolesDeactivate, ct);
        if (role.IsSystemRole) throw new SecurityOperationException(409, "Los roles del sistema conservan su estado.");
        var previous = role.IsActive;
        role.IsActive = active;
        IdentityService.DemandIdentity(await roles.UpdateAsync(role));
        await ValidateHierarchyAsync(ct);
        await RecordAsync(role, active ? "Activated" : "Deactivated", 204, new(Active: previous), new(Active: active), ct);
        await transaction.CommitAsync(ct);
    }

    public async Task AssignPermissionsAsync(Guid actor, Guid id, string[] requested, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var (role, scope) = await WritableAsync(actor, id, PermissionCatalog.RolesAssignPermissions, ct);
        var codes = requested.Distinct(StringComparer.Ordinal).Order().ToArray();
        var existing = await db.RolePermissions.Where(x => x.RoleId == id).ToArrayAsync(ct);
        var previous = existing.Select(x => x.PermissionCode).Order().ToArray();
        if (codes.Except(PermissionCatalog.All, StringComparer.Ordinal).Any() ||
            codes.Except(previous, StringComparer.Ordinal).Concat(previous.Except(codes, StringComparer.Ordinal)).Any(x => !scope.Allows(x)))
        {
            throw new SecurityOperationException(403, "No se pueden administrar esos permisos.");
        }

        db.RolePermissions.RemoveRange(existing.Where(x => !codes.Contains(x.PermissionCode, StringComparer.Ordinal)));
        db.RolePermissions.AddRange(codes.Except(previous, StringComparer.Ordinal)
            .Select(code => new RolePermission { RoleId = id, PermissionCode = code }));
        await RecordAsync(role, "PermissionsChanged", 204, new(PermissionCodes: previous), new(PermissionCodes: codes), ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<CmmcRole> ReadableAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var access = await directory.RequireAsync(actor, PermissionCatalog.RolesRead, ct);
        var role = await FindAsync(id, ct);
        if (!access.SuperAdmin && role.Level < access.Level) throw new SecurityOperationException(404, "Rol no disponible.");
        return role;
    }

    private async Task<(CmmcRole Role, AccessScope Scope)> WritableAsync(Guid actor, Guid id, string permission, CancellationToken ct)
    {
        var scope = await directory.RequireAsync(actor, permission, ct);
        var role = await FindAsync(id, ct);
        if (role.Name == BuiltInRoles.SuperAdmin || scope.RoleCodes.Contains(role.Name!))
        {
            throw new SecurityOperationException(403, "El rol está protegido para esta operación.");
        }

        DemandLevel(scope, role.Level);
        if (!scope.SuperAdmin)
        {
            var allowed = await directory.VisibleAsync(scope, false, false, true, ct) ?? [];
            if (await db.UserRoles.AnyAsync(x => x.RoleId == id && !allowed.Contains(x.UserId), ct))
            {
                throw new SecurityOperationException(403, "El rol se usa fuera de la rama autorizada.");
            }
        }

        return (role, scope);
    }

    private async Task<CmmcRole> FindAsync(Guid id, CancellationToken ct) =>
        await db.Roles.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new SecurityOperationException(404, "Rol no disponible.");

    private static void DemandLevel(AccessScope scope, int level)
    {
        if (level <= scope.Level) throw new SecurityOperationException(403, "El nivel del rol supera el alcance autorizado.");
    }

    private async Task ValidateHierarchyAsync(CancellationToken ct)
    {
        if (!(await directory.GraphAsync(ct)).IsValid()) throw new SecurityOperationException(409, "Los niveles deben respetar la jerarquía.");
    }

    private static string Code(string name)
    {
        var value = name.Trim().ToUpperInvariant();
        if (value.Length is < 3 or > 64 || value.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new SecurityOperationException(400, "Usá letras, números y guiones bajos en el código de rol.");
        }

        return value;
    }

    private Task RecordAsync(CmmcRole role, string action, int code, AuditValues? before, AuditValues? after, CancellationToken ct) =>
        audit.RecordAsync(new("Administration", "Roles", action, code, EntityId: role.Id, EntityType: "Role", Previous: before, Current: after), ct);
}
