namespace CMMC.Application.Security;

public interface IAuditService
{
    Task RecordAsync(AuditEvent action, CancellationToken cancellationToken, AuditContext? capturedContext = null);
}

public sealed record AuditEvent(string EventType, string Module, string Action, int StatusCode, Guid? TargetUserId = null,
    Guid? EntityId = null, string? EntityType = null, AuditValues? Previous = null, AuditValues? Current = null);

public sealed record AuditValues(bool? Active = null, Guid? ManagerUserId = null, int? Level = null,
    IReadOnlyList<string>? RoleCodes = null, IReadOnlyList<string>? PermissionCodes = null);

public sealed record AuditContext(Guid? ActorUserId, Guid? SessionId, string CorrelationId,
    string? Method, string? RouteTemplate, string? IpAddress, string? UserAgent, long DurationMs);

public interface IAuditContextAccessor
{
    AuditContext Current { get; }
    void EstablishActor(Guid userId, Guid sessionId);
}

public sealed record AuditQuery(Guid? UserId, string? Role, string? Module, string? Action, string? Result,
    DateTimeOffset? From, DateTimeOffset? To, string? Search, bool Ascending = false, int Offset = 0, int Limit = 25,
    Guid? EntityId = null);

public sealed record AuditEntry(long Id, Guid? ActorUserId, string? ActorUserName, string ActorRoles, int? ActorHierarchyLevel,
    Guid? TargetUserId, Guid? SessionId, string CorrelationId, string EventType, string Module, string Action, string? EntityType,
    Guid? EntityId, string Description, string? PreviousValues, string? NewValues, string? HttpMethod, string? Endpoint,
    int StatusCode, string Result, string? IpAddress, string? UserAgent, long DurationMs, DateTimeOffset CreatedAtUtc);

public sealed record AuditCount(string Result, int Count);
