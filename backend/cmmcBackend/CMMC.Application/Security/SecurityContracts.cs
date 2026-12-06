using System.ComponentModel.DataAnnotations;

namespace CMMC.Application.Security;

public sealed record LoginRequest(
    [Required, StringLength(256)] string Login,
    [Required, StringLength(256)] string Password,
    bool Remember);
public sealed record VerifyRequest([Required, StringLength(64)] string Code, [StringLength(128)] string? Challenge, bool Recovery);
public sealed record ConfirmEmailRequest(Guid UserId, [Required, StringLength(4096)] string Token);
public sealed record ForgotPasswordRequest([EmailAddress, Required, StringLength(256)] string Email);
public sealed record ResetPasswordRequest(Guid UserId, [Required, StringLength(4096)] string Token, [Required, StringLength(256, MinimumLength = 12)] string Password);
public sealed record ChangePasswordRequest([Required, StringLength(256)] string CurrentPassword, [Required, StringLength(256, MinimumLength = 12)] string Password);
public sealed record PasswordProof([Required, StringLength(256)] string Password, [Required, StringLength(32)] string Code);
public sealed record AdminPasswordRequest([Required, StringLength(256, MinimumLength = 12)] string Password);

public sealed record UserProfile(Guid Id, string UserName, string Email, string FirstName, string LastName,
    bool EmailConfirmed, bool TwoFactorEnabled, bool MustChangePassword, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);
public sealed record AccessResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, bool MustChangePassword);
public sealed record LoginChallengeResponse(string Challenge);
public sealed record AuthenticatorSetup(string SharedKey, string Uri);
public sealed record RecoveryCodes(IReadOnlyList<string> Codes);

public sealed record CreateUserRequest(
    [Required, StringLength(64, MinimumLength = 3)] string UserName,
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(80)] string FirstName, [Required, StringLength(80)] string LastName,
    Guid ManagerUserId,
    [Required, StringLength(256, MinimumLength = 12)] string Password);
public sealed record UpdateUserRequest([Required, StringLength(80)] string FirstName, [Required, StringLength(80)] string LastName,
    [EmailAddress, StringLength(256)] string? Email = null);
public sealed record UserStatusRequest(bool Active);
public sealed record AssignRolesRequest([Required, MaxLength(24)] Guid[] RoleIds);
public sealed record AssignManagerRequest(Guid ManagerUserId);
public sealed record WriteRoleRequest([Required, StringLength(64, MinimumLength = 3)] string Name,
    [Required, StringLength(80)] string DisplayName, [Range(2, 9999)] int Level);
public sealed record AssignPermissionsRequest([Required, MaxLength(100)] string[] Permissions);
public sealed record UserPermissionRequest([Required, StringLength(64)] string Permission, bool Granted);
public sealed record OrganizationNameRequest([Required, StringLength(80)] string Name);

public sealed record UserSummary(Guid Id, string UserName, string Email, string FirstName, string LastName, Guid? ManagerUserId,
    bool Active, DateTimeOffset? LastLoginAtUtc, int Level, IReadOnlyList<string> Roles);
public sealed record HierarchyNode(Guid Id, string DisplayName, Guid? ManagerUserId, int Level);
public sealed record HierarchyView(IReadOnlyList<HierarchyNode> Managers, IReadOnlyList<HierarchyNode> Subordinates);
public sealed record RoleSummary(Guid Id, string Code, string DisplayName, int Level, bool Active, bool System);
public sealed record SessionSummary(Guid Id, Guid UserId, DateTimeOffset Created, DateTimeOffset LastSeen, DateTimeOffset Expires,
    bool Remembered, bool Current);

public sealed record Page<T>(IReadOnlyList<T> Items, int Total, int Offset, int Limit);

public sealed class SecurityOperationException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
