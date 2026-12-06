using System.Text.Json;
using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

public sealed class AuditService(CmmcDbContext db, IAuditContextAccessor accessor, SecurityDirectory directory, TimeProvider clock) : IAuditService
{
    public async Task RecordAsync(AuditEvent action, CancellationToken cancellationToken, AuditContext? capturedContext = null)
    {
        var context = capturedContext ?? accessor.Current;
        var actor = context.ActorUserId is Guid id
            ? await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            : null;
        var scope = actor is null ? null : await directory.FindAsync(actor.Id, cancellationToken);
        var type = Identifier(action.EventType);
        var module = Identifier(action.Module);
        var actionName = Identifier(action.Action);
        var row = new AuditLog
        {
            ActorUserId = actor?.Id,
            ActorUserName = actor?.UserName,
            ActorRoles = scope is null ? "" : $"|{string.Join('|', scope.RoleCodes)}|",
            ActorHierarchyLevel = scope?.Level,
            TargetUserId = action.TargetUserId,
            SessionId = context.SessionId,
            CorrelationId = context.CorrelationId,
            EventType = type,
            Module = module,
            Action = actionName,
            Description = $"{module}.{actionName}",
            EntityType = action.EntityType is null ? null : Identifier(action.EntityType),
            EntityId = action.EntityId,
            PreviousValues = action.Previous is null ? null : JsonSerializer.Serialize(action.Previous),
            NewValues = action.Current is null ? null : JsonSerializer.Serialize(action.Current),
            HttpMethod = context.Method,
            Endpoint = context.RouteTemplate,
            StatusCode = action.StatusCode,
            Result = action.StatusCode switch
            {
                401 or 403 => "Denied",
                >= 400 => "Failure",
                _ => "Success",
            },
            IpAddress = context.IpAddress,
            UserAgent = context.UserAgent,
            DurationMs = context.DurationMs,
            CreatedAtUtc = clock.GetUtcNow(),
        };

        if (scope is not null)
        {
            var graph = await directory.GraphAsync(cancellationToken);
            foreach (var parent in graph.Ancestors(scope.UserId).Where(x => x.Level < scope.Level))
            {
                row.Audience.Add(new AuditAudience { ViewerUserId = parent.Id });
            }
        }

        db.AuditLogs.Add(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string Identifier(string value) =>
        value.Length is > 0 and <= 64 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')
            ? value
            : throw new ArgumentException("El identificador de auditoría no es válido.", nameof(value));
}

public sealed class AuditReader(CmmcDbContext db, SecurityDirectory directory)
{
    public async Task<Page<AuditEntry>> ListAsync(Guid actor, AuditQuery filter, CancellationToken cancellationToken)
    {
        var query = await BuildQueryAsync(actor, filter, false, cancellationToken);
        var total = await query.CountAsync(cancellationToken);
        var offset = Math.Max(filter.Offset, 0);
        var limit = Math.Clamp(filter.Limit, 1, 100);
        var items = await Project(Sort(query, filter.Ascending).Skip(offset).Take(limit)).ToArrayAsync(cancellationToken);
        return new(items, total, offset, limit);
    }

    public async Task<AuditEntry?> FindAsync(Guid actor, long id, CancellationToken cancellationToken)
    {
        var query = await BuildQueryAsync(actor, new(null, null, null, null, null, null, null, null), false, cancellationToken);
        return await Project(query.Where(x => x.Id == id)).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<AuditCount[]> StatisticsAsync(Guid actor, AuditQuery filter, CancellationToken cancellationToken)
    {
        var query = await BuildQueryAsync(actor, filter, false, cancellationToken);
        return await query.GroupBy(x => x.Result).Select(group => new AuditCount(group.Key, group.Count()))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<AuditEntry[]> ExportAsync(Guid actor, AuditQuery filter, CancellationToken cancellationToken)
    {
        var query = await BuildQueryAsync(actor, filter, true, cancellationToken);
        return await Project(Sort(query, filter.Ascending).Take(5000)).ToArrayAsync(cancellationToken);
    }

    private async Task<IQueryable<AuditLog>> BuildQueryAsync(Guid actor, AuditQuery filter, bool exporting, CancellationToken cancellationToken)
    {
        var rows = await AuthorizedRowsAsync(actor, exporting, cancellationToken);
        return Filter(rows, filter);
    }

    private async Task<IQueryable<AuditLog>> AuthorizedRowsAsync(Guid actor, bool exporting, CancellationToken cancellationToken)
    {
        var access = await directory.FindAsync(actor, cancellationToken);
        var all = access?.Allows(PermissionCatalog.AuditReadAll) == true;
        var own = access?.Allows(PermissionCatalog.AuditReadOwn) == true;
        var hierarchy = access?.Allows(PermissionCatalog.AuditReadHierarchy) == true;
        if (access is null || !(all || own || hierarchy) || exporting && !access.Allows(PermissionCatalog.AuditExport))
        {
            throw new SecurityOperationException(403, "Permiso insuficiente.");
        }

        IQueryable<AuditLog> rows = db.AuditLogs.AsNoTracking();
        if (!all)
        {
            var ids = await directory.VisibleAsync(access, false, false, hierarchy, cancellationToken) ?? [];
            rows = rows.Where(x => own && x.ActorUserId == actor ||
                x.ActorUserId.HasValue && ids.Contains(x.ActorUserId.Value) &&
                x.Audience.Any(a => a.ViewerUserId == actor));
        }

        return rows;
    }

    private static IQueryable<AuditLog> Filter(IQueryable<AuditLog> rows, AuditQuery filter)
    {
        if (filter.UserId is Guid userId) rows = rows.Where(x => x.ActorUserId == userId);
        if (filter.EntityId is Guid entity) rows = rows.Where(x => x.EntityId == entity);
        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var role = $"|{filter.Role}|";
            rows = rows.Where(x => x.ActorRoles.Contains(role));
        }

        if (!string.IsNullOrWhiteSpace(filter.Module)) rows = rows.Where(x => x.Module == filter.Module);
        if (!string.IsNullOrWhiteSpace(filter.Action)) rows = rows.Where(x => x.Action == filter.Action);
        if (!string.IsNullOrWhiteSpace(filter.Result)) rows = rows.Where(x => x.Result == filter.Result);
        if (filter.From is not null) rows = rows.Where(x => x.CreatedAtUtc >= filter.From);
        if (filter.To is not null) rows = rows.Where(x => x.CreatedAtUtc <= filter.To);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            rows = rows.Where(x => x.Description.Contains(filter.Search) ||
                x.ActorUserName != null && x.ActorUserName.Contains(filter.Search) || x.CorrelationId == filter.Search);
        }

        return rows;
    }

    private static IOrderedQueryable<AuditLog> Sort(IQueryable<AuditLog> query, bool ascending) => ascending
        ? query.OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id)
        : query.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id);

    private static IQueryable<AuditEntry> Project(IQueryable<AuditLog> query) => query.Select(x => new AuditEntry(
        x.Id, x.ActorUserId, x.ActorUserName, x.ActorRoles, x.ActorHierarchyLevel, x.TargetUserId, x.SessionId, x.CorrelationId,
        x.EventType, x.Module, x.Action, x.EntityType, x.EntityId, x.Description, x.PreviousValues, x.NewValues, x.HttpMethod,
        x.Endpoint, x.StatusCode, x.Result, x.IpAddress, x.UserAgent, x.DurationMs, x.CreatedAtUtc));
}
