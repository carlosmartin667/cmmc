using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

public sealed record UserEmailChange(bool Changed, string? PreviousConfirmedAddress);

public sealed class UserAdministration(CmmcDbContext db, UserManager<CmmcUser> users, SecurityDirectory directory,
    SecurityWrite securityWrite, SessionService sessions, IAuditService audit, TimeProvider clock)
{
    private const string AccessEvent = "Access";
    private const string UsersModule = "Users";

    public async Task<Page<UserSummary>> ListAsync(Guid actor, string? search, bool? active, int offset, int limit, CancellationToken ct)
    {
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersRead, ct);
        var ids = await directory.VisibleAsync(access, true, access.SuperAdmin, true, ct);
        var rows = db.Users.AsNoTracking();
        if (ids is not null) rows = rows.Where(x => ids.Contains(x.Id));
        if (active.HasValue) rows = rows.Where(x => x.IsActive == active);
        if (!string.IsNullOrWhiteSpace(search))
        {
            rows = rows.Where(x => x.UserName!.Contains(search) || x.FirstName.Contains(search) ||
                x.LastName.Contains(search) || x.Email!.Contains(search));
        }

        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);
        var count = await rows.CountAsync(ct);
        var page = await rows.OrderBy(x => x.NormalizedUserName).ThenBy(x => x.Id).Skip(offset).Take(limit).ToArrayAsync(ct);
        var summaries = await SummarizeAsync(page, ct);
        await audit.RecordAsync(new(AccessEvent, UsersModule, "List", 200), ct);
        return new(summaries, count, offset, limit);
    }

    public async Task<UserSummary> GetAsync(Guid actor, Guid target, CancellationToken ct)
    {
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersRead, ct);
        await directory.DemandTargetAsync(access, target, false, ct);
        var user = await UserAsync(target, ct);
        var results = await SummarizeAsync([user], ct);
        await audit.RecordAsync(new(AccessEvent, UsersModule, "Read", 200, target, target, "User"), ct);
        return results[0];
    }

    public async Task<Guid> CreateAsync(Guid actor, CreateUserRequest request, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersCreate, ct);
        if (!access.SuperAdmin && actor != request.ManagerUserId)
        {
            await directory.DemandTargetAsync(access, request.ManagerUserId, false, ct);
        }

        await UserAsync(request.ManagerUserId, ct);
        if (request.UserName.Contains('@')) throw new SecurityOperationException(400, "El nombre de usuario no admite el carácter @.");
        var user = new CmmcUser
        {
            Id = Guid.NewGuid(),
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            ManagerUserId = request.ManagerUserId,
            CreatedByUserId = actor,
            CreatedAtUtc = clock.GetUtcNow(),
            MustChangePassword = true,
        };
        IdentityService.DemandIdentity(await users.CreateAsync(user, request.Password));
        await ValidateHierarchyAsync(ct);
        await RecordAsync(user, "Created", 201, null, new(Active: true, ManagerUserId: user.ManagerUserId), ct);
        await transaction.CommitAsync(ct);
        return user.Id;
    }

    public async Task<UserEmailChange> UpdateAsync(Guid actor, Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var user = await WritableAsync(actor, id, PermissionCatalog.UsersUpdate, ct);
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        var nextEmail = request.Email?.Trim();
        var emailChanged = nextEmail is not null && !string.Equals(nextEmail, user.Email, StringComparison.OrdinalIgnoreCase);
        var previous = emailChanged && user.EmailConfirmed ? user.Email : null;
        if (emailChanged)
        {
            IdentityService.DemandIdentity(await users.SetEmailAsync(user, nextEmail));
            await sessions.RevokeAllForUserAsync(id, ct);
            await RecordAsync(user, "EmailChanged", 204, null, null, ct);
        }

        await SaveAsync(user, actor);
        await RecordAsync(user, "Updated", 204, null, null, ct);
        await transaction.CommitAsync(ct);
        return new(emailChanged, previous);
    }

    public async Task<bool> SetStatusAsync(Guid actor, Guid id, bool active, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var user = await WritableAsync(actor, id, active ? PermissionCatalog.UsersActivate : PermissionCatalog.UsersDeactivate, ct);
        var before = user.IsActive;
        if (!active && before)
        {
            await PreserveLastSuperAsync(user, ct);
            await sessions.RevokeAllForUserAsync(id, ct);
        }

        user.IsActive = active;
        await SaveAsync(user, actor);
        await RecordAsync(user, active ? "Activated" : "Deactivated", 204, new(Active: before), new(Active: active), ct);
        await transaction.CommitAsync(ct);
        return before != active;
    }

    public async Task AssignRolesAsync(Guid actor, Guid id, Guid[] roleIds, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersAssignRoles, ct);
        await directory.DemandTargetAsync(access, id, true, ct);
        var user = await UserAsync(id, ct);
        roleIds = roleIds.Distinct().ToArray();
        var roles = await db.Roles.Where(x => roleIds.Contains(x.Id) && x.IsActive).ToArrayAsync(ct);
        if (roles.Length != roleIds.Length) throw new SecurityOperationException(400, "Uno de los roles no está disponible.");
        var previous = (await users.GetRolesAsync(user)).ToArray();
        if (!access.SuperAdmin)
        {
            var existing = await db.Roles.Where(x => previous.Contains(x.Name!)).ToListAsync(ct);
            var managedRoleIds = roles.Select(x => x.Id).ToArray();
            var granted = await db.RolePermissions.Where(x => managedRoleIds.Contains(x.RoleId))
                .Select(x => x.PermissionCode).Distinct().ToArrayAsync(ct);
            if (roles.Concat(existing).Any(x => x.Level <= access.Level) || granted.Any(x => !access.Allows(x)))
            {
                throw new SecurityOperationException(403, "No se pueden asignar esos roles.");
            }
        }

        var codes = roles.Select(x => x.Name!).Order().ToArray();
        if (!codes.Contains(BuiltInRoles.SuperAdmin)) await PreserveLastSuperAsync(user, ct);
        var previousManager = user.ManagerUserId;
        if (codes.Contains(BuiltInRoles.SuperAdmin)) user.ManagerUserId = null;
        IdentityService.DemandIdentity(await users.RemoveFromRolesAsync(user, previous.Except(codes)));
        IdentityService.DemandIdentity(await users.AddToRolesAsync(user, codes.Except(previous)));
        await SaveAsync(user, actor);
        await ValidateHierarchyAsync(ct);
        await RecordAsync(user, "RolesChanged", 204,
            new(ManagerUserId: previousManager, RoleCodes: previous), new(ManagerUserId: user.ManagerUserId, RoleCodes: codes), ct);
        await transaction.CommitAsync(ct);
    }

    public async Task AssignPermissionAsync(Guid actor, Guid id, UserPermissionRequest request, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var access = await directory.RequireAsync(actor, PermissionCatalog.RolesAssignPermissions, ct);
        await directory.DemandTargetAsync(access, id, true, ct);
        var user = await UserAsync(id, ct);
        if (!PermissionCatalog.All.Contains(request.Permission, StringComparer.Ordinal) || !access.Allows(request.Permission))
        {
            throw new SecurityOperationException(403, "No se puede administrar ese permiso.");
        }

        var assignment = await db.UserPermissions.FindAsync([id, request.Permission], ct);
        if (request.Granted && assignment is null)
        {
            db.UserPermissions.Add(new UserPermission { UserId = id, PermissionCode = request.Permission });
        }
        else if (!request.Granted && assignment is not null)
        {
            db.UserPermissions.Remove(assignment);
        }

        await RecordAsync(user, request.Granted ? "PermissionGranted" : "PermissionRevoked", 204,
            new(PermissionCodes: assignment is null ? [] : [request.Permission]),
            new(PermissionCodes: request.Granted ? [request.Permission] : []), ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<string[]> PermissionsAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersRead, ct);
        await directory.DemandTargetAsync(access, id, false, ct);
        await UserAsync(id, ct);
        var assigned = await db.UserPermissions.Where(x => x.UserId == id).OrderBy(x => x.PermissionCode)
            .Select(x => x.PermissionCode).ToArrayAsync(ct);
        await audit.RecordAsync(new(AccessEvent, UsersModule, "PermissionsRead", 200, id), ct);
        return assigned;
    }

    public async Task AssignManagerAsync(Guid actor, Guid id, Guid managerId, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersManageHierarchy, ct);
        await directory.DemandTargetAsync(access, id, true, ct);
        await directory.DemandTargetAsync(access, managerId, false, ct);
        var user = await UserAsync(id, ct);
        var manager = await UserAsync(managerId, ct);
        var graph = await directory.GraphAsync(ct);
        if (!manager.IsActive || managerId == id || graph.Descendants(id).Any(x => x.Id == managerId) ||
            graph.Find(managerId)!.Level >= graph.Find(id)!.Level)
        {
            throw new SecurityOperationException(409, "La relación jerárquica no es válida.");
        }

        var previous = user.ManagerUserId;
        user.ManagerUserId = managerId;
        await SaveAsync(user, actor);
        await RecordAsync(user, "ManagerChanged", 204, new(ManagerUserId: previous), new(ManagerUserId: managerId), ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<HierarchyView> HierarchyAsync(Guid actor, Guid id, bool direct, CancellationToken ct)
    {
        var access = await directory.RequireAsync(actor, PermissionCatalog.UsersRead, ct);
        await directory.DemandTargetAsync(access, id, false, ct);
        var graph = await directory.GraphAsync(ct);
        var anchor = graph.Find(id) ?? throw new SecurityOperationException(404, "Usuario no disponible.");
        var descendants = graph.Descendants(id).Where(x => !direct || x.ManagerId == id).Prepend(anchor).ToArray();
        var ancestors = graph.Ancestors(id).ToArray();
        var ids = descendants.Concat(ancestors).Select(x => x.Id).ToArray();
        var names = await db.Users.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FirstName + " " + x.LastName, ct);
        HierarchyNode Map(DirectoryEntry entry) => new(entry.Id, names[entry.Id], entry.ManagerId, entry.Level);
        await audit.RecordAsync(new(AccessEvent, "Hierarchy", "Read", 200, id), ct);
        return new(ancestors.Select(Map).ToArray(), descendants.Select(Map).ToArray());
    }

    public async Task ResetAsync(Guid actor, Guid id, string password, CancellationToken ct)
    {
        await using var transaction = await securityWrite.BeginAsync(ct);
        var user = await WritableAsync(actor, id, PermissionCatalog.UsersResetPassword, ct);
        user.MustChangePassword = true;
        IdentityService.DemandIdentity(await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), password));
        var wasLocked = await users.IsLockedOutAsync(user);
        IdentityService.DemandIdentity(await users.SetLockoutEndDateAsync(user, null));
        IdentityService.DemandIdentity(await users.ResetAccessFailedCountAsync(user));
        await sessions.RevokeAllForUserAsync(id, ct);
        await SaveAsync(user, actor);
        if (wasLocked) await RecordAsync(user, "Unlocked", 204, null, null, ct);
        await RecordAsync(user, "PasswordReset", 204, null, null, ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<UserSummary[]> SummarizeAsync(CmmcUser[] rows, CancellationToken ct)
    {
        var ids = rows.Select(x => x.Id).ToArray();
        var memberships = await (from membership in db.UserRoles
                                 join role in db.Roles on membership.RoleId equals role.Id
                                 where ids.Contains(membership.UserId) && role.IsActive
                                 select new { membership.UserId, role.Level, role.Name }).ToListAsync(ct);
        var byUser = memberships.ToLookup(x => x.UserId);
        return rows.Select(user => new UserSummary(user.Id, user.UserName!, user.Email!, user.FirstName, user.LastName,
            user.ManagerUserId, user.IsActive, user.LastLoginAtUtc,
            byUser[user.Id].Select(x => x.Level).DefaultIfEmpty(BuiltInRoles.DefaultLevel).Min(),
            byUser[user.Id].Select(x => x.Name!).Order().ToArray())).ToArray();
    }

    private async Task<CmmcUser> WritableAsync(Guid actor, Guid id, string permission, CancellationToken ct)
    {
        var access = await directory.RequireAsync(actor, permission, ct);
        await directory.DemandTargetAsync(access, id, true, ct);
        return await UserAsync(id, ct);
    }

    private async Task<CmmcUser> UserAsync(Guid id, CancellationToken ct) =>
        await db.Users.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new SecurityOperationException(404, "Usuario no disponible.");

    private async Task PreserveLastSuperAsync(CmmcUser user, CancellationToken ct)
    {
        if (!user.IsActive || !await users.IsInRoleAsync(user, BuiltInRoles.SuperAdmin)) return;
        var others = from membership in db.UserRoles
                     join role in db.Roles on membership.RoleId equals role.Id
                     join member in db.Users on membership.UserId equals member.Id
                     where role.Name == BuiltInRoles.SuperAdmin && member.IsActive && member.Id != user.Id
                     select member.Id;
        if (!await others.AnyAsync(ct)) throw new SecurityOperationException(409, "Debe permanecer un superadministrador activo.");
    }

    private async Task ValidateHierarchyAsync(CancellationToken ct)
    {
        if (!(await directory.GraphAsync(ct)).IsValid()) throw new SecurityOperationException(409, "Los niveles deben respetar la jerarquía.");
    }

    private Task SaveAsync(CmmcUser user, Guid actor)
    {
        user.UpdatedByUserId = actor;
        user.UpdatedAtUtc = clock.GetUtcNow();
        return PersistAsync(user);
    }

    private async Task PersistAsync(CmmcUser user) => IdentityService.DemandIdentity(await users.UpdateAsync(user));

    private Task RecordAsync(CmmcUser user, string action, int status, AuditValues? before, AuditValues? after, CancellationToken ct) =>
        audit.RecordAsync(new("Administration", UsersModule, action, status, user.Id, user.Id, "User", before, after), ct);
}
