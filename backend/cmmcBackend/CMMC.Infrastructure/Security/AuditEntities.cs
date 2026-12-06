namespace CMMC.Infrastructure.Security;

public sealed class AuditLog
{
    public long Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? ActorUserName { get; set; }
    public string ActorRoles { get; set; } = "";
    public int? ActorHierarchyLevel { get; set; }
    public Guid? TargetUserId { get; set; }
    public Guid? SessionId { get; set; }
    public string CorrelationId { get; set; } = "";
    public string EventType { get; set; } = "";
    public string Module { get; set; } = "";
    public string Action { get; set; } = "";
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string Description { get; set; } = "";
    public string? PreviousValues { get; set; }
    public string? NewValues { get; set; }
    public string? HttpMethod { get; set; }
    public string? Endpoint { get; set; }
    public int StatusCode { get; set; }
    public string Result { get; set; } = "";
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public long DurationMs { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public ICollection<AuditAudience> Audience { get; } = [];
}

public sealed class AuditAudience
{
    public long AuditLogId { get; set; }
    public Guid ViewerUserId { get; set; }
}
