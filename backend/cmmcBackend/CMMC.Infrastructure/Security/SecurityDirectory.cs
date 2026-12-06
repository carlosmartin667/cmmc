using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

public sealed record AccessScope(Guid UserId, int Level, bool SuperAdmin, bool MustChangePassword,
    IReadOnlyList<string> RoleCodes, IReadOnlySet<string> Permissions)
{
    public bool Allows(string permission) => !MustChangePassword && Permissions.Contains(permission);
}

public sealed record DirectoryEntry(Guid Id, Guid? ManagerId, int Level);

public sealed class HierarchyGraph(IEnumerable<DirectoryEntry> nodes)
{
    private readonly Dictionary<Guid, DirectoryEntry> entries = nodes.ToDictionary(x => x.Id);
    private readonly ILookup<Guid?, DirectoryEntry> children = nodes.ToLookup(x => x.ManagerId);

    public DirectoryEntry? Find(Guid id) => entries.GetValueOrDefault(id);

    public IEnumerable<DirectoryEntry> Ancestors(Guid id)
    {
        var seen = new HashSet<Guid> { id };
        while (entries.GetValueOrDefault(id)?.ManagerId is Guid manager && seen.Add(manager) &&
               entries.TryGetValue(manager, out var parent))
        {
            yield return parent;
            id = manager;
        }
    }

    public IEnumerable<DirectoryEntry> Descendants(Guid id)
    {
        var seen = new HashSet<Guid> { id };
        var next = new Queue<Guid>();
        next.Enqueue(id);
        while (next.TryDequeue(out var manager))
        {
            foreach (var child in children[manager].Where(x => seen.Add(x.Id)))
            {
                yield return child;
                next.Enqueue(child.Id);
            }
        }
    }

    public bool IsValid() => entries.Values.All(entry => entry.ManagerId is not Guid manager ||
        entries.TryGetValue(manager, out var parent) && parent.Level < entry.Level);
}

public sealed class SecurityDirectory(CmmcDbContext db)
{
    public async Task<UserProfile> ProfileAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);
        var access = await FindAsync(id, cancellationToken);
        if (user is null || access is null) throw new SecurityOperationException(401, "Autenticación requerida.");
        return new(user.Id, user.UserName!, user.Email!, user.FirstName, user.LastName, user.EmailConfirmed,
            user.TwoFactorEnabled, user.MustChangePassword, access.RoleCodes, access.MustChangePassword ? [] : access.Permissions.Order().ToArray());
    }

    public async Task<AccessScope?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().Where(x => x.Id == id && x.IsActive)
            .Select(x => new { x.MustChangePassword }).SingleOrDefaultAsync(cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roles = await (from membership in db.UserRoles.AsNoTracking()
                           join role in db.Roles.AsNoTracking() on membership.RoleId equals role.Id
                           where membership.UserId == id && role.IsActive
                           select new { role.Id, role.Name, role.Level }).ToListAsync(cancellationToken);
        var roleIds = roles.Select(x => x.Id).ToArray();
        var super = roles.Any(x => x.Name == BuiltInRoles.SuperAdmin);
        var permissions = super
            ? PermissionCatalog.All
            : await db.RolePermissions.Where(x => roleIds.Contains(x.RoleId)).Select(x => x.PermissionCode)
                .Union(db.UserPermissions.Where(x => x.UserId == id).Select(x => x.PermissionCode)).ToListAsync(cancellationToken);
        return new AccessScope(id, roles.Select(x => x.Level).DefaultIfEmpty(BuiltInRoles.DefaultLevel).Min(),
            super, user.MustChangePassword, roles.Select(x => x.Name!).Order().ToArray(), permissions.ToHashSet(StringComparer.Ordinal));
    }

    public async Task<HierarchyGraph> GraphAsync(CancellationToken cancellationToken)
    {
        var nodes = await db.Users.AsNoTracking().Select(user => new DirectoryEntry(user.Id, user.ManagerUserId,
            (from membership in db.UserRoles
             join role in db.Roles on membership.RoleId equals role.Id
             where membership.UserId == user.Id && role.IsActive
             select (int?)role.Level).Min() ?? BuiltInRoles.DefaultLevel)).ToListAsync(cancellationToken);
        return new HierarchyGraph(nodes);
    }

    public async Task<AccessScope> RequireAsync(Guid actor, string permission, CancellationToken cancellationToken)
    {
        var scope = await FindAsync(actor, cancellationToken);
        if (scope?.Allows(permission) != true)
        {
            throw new SecurityOperationException(403, "Permiso insuficiente.");
        }

        return scope;
    }

    public async Task<Guid[]?> VisibleAsync(AccessScope scope, bool includeSelf, bool allowAll, bool allowHierarchy, CancellationToken cancellationToken)
    {
        if (allowAll)
        {
            return null;
        }

        var ids = includeSelf ? new List<Guid> { scope.UserId } : [];
        if (allowHierarchy)
        {
            var graph = await GraphAsync(cancellationToken);
            ids.AddRange(graph.Descendants(scope.UserId).Where(x => x.Level > scope.Level).Select(x => x.Id));
        }

        return ids.ToArray();
    }

    public async Task DemandTargetAsync(AccessScope scope, Guid target, bool write, CancellationToken cancellationToken)
    {
        if (write && target == scope.UserId)
        {
            throw new SecurityOperationException(403, "La operación requiere otro administrador.");
        }

        if (scope.SuperAdmin || !write && target == scope.UserId)
        {
            return;
        }

        var tree = await GraphAsync(cancellationToken);
        if (!tree.Descendants(scope.UserId).Any(x => x.Id == target && x.Level > scope.Level))
        {
            throw new SecurityOperationException(404, "El recurso solicitado no está disponible.");
        }
    }

}
