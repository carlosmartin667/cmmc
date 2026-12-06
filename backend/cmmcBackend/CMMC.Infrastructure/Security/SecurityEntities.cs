using Microsoft.AspNetCore.Identity;

namespace CMMC.Infrastructure.Security;

public sealed class CmmcUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
    public Guid? ManagerUserId { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public DateTimeOffset? LastLoginAtUtc { get; set; }
}

public sealed class CmmcRole : IdentityRole<Guid>
{
    public string DisplayName { get; set; } = "";
    public int Level { get; set; }
    public bool IsSystemRole { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Permission
{
    public string Code { get; set; } = "";
}

public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public string PermissionCode { get; set; } = "";
}

public sealed class UserPermission
{
    public Guid UserId { get; set; }
    public string PermissionCode { get; set; } = "";
}

public sealed class UserSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public CmmcUser User { get; set; } = null!;
    public string SecurityStamp { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset LastSeenAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public bool Remembered { get; set; }
}

public sealed class RefreshToken
{
    public string Hash { get; set; } = "";
    public Guid SessionId { get; set; }
    public UserSession Session { get; set; } = null!;
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? UsedAtUtc { get; set; }
}

public sealed class LoginChallenge
{
    public string Hash { get; set; } = "";
    public Guid UserId { get; set; }
    public string SecurityStamp { get; set; } = "";
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public bool Remembered { get; set; }
}

public sealed class SystemSetting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
