using System.Security.Cryptography;
using System.Text;
using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CMMC.Infrastructure.Security;

public sealed class SessionOptions
{
    public int AccessMinutes { get; set; } = 15;
    public int IdleMinutes { get; set; } = 30;
    public int AbsoluteHours { get; set; } = 8;
    public int RememberDays { get; set; } = 7;

    public bool IsValid() => AccessMinutes is >= 1 and <= 15 && IdleMinutes is >= 1 and <= 120 &&
        AbsoluteHours is >= 1 and <= 24 && RememberDays is >= 1 and <= 7;
}

public sealed record SessionGrant(Guid UserId, Guid SessionId, string RefreshToken, DateTimeOffset ExpiresAtUtc, bool Remembered, bool MustChangePassword);

public sealed class SessionService(CmmcDbContext db, SecurityWrite securityWrite, IAuditService audit,
    IAuditContextAccessor context, SecurityDirectory directory, TimeProvider clock, IOptions<SessionOptions> options)
{
    private const string SessionEvent = "Session";
    private const string SessionsModule = "Sessions";

    private SessionOptions Settings => options.Value;

    public async Task<SessionGrant> OpenAsync(CmmcUser user, bool remember, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            SecurityStamp = user.SecurityStamp!,
            CreatedAtUtc = now,
            LastSeenAtUtc = now,
            ExpiresAtUtc = remember ? now.AddDays(Settings.RememberDays) : now.AddHours(Settings.AbsoluteHours),
            Remembered = remember,
        };
        db.UserSessions.Add(session);
        var grant = Rotate(session);
        context.EstablishActor(user.Id, session.Id);
        await audit.RecordAsync(new(SessionEvent, SessionsModule, "Created", 200, user.Id, session.Id, SessionEvent), cancellationToken);
        return grant;
    }

    public async Task<SessionGrant?> RefreshAsync(string? value, CancellationToken cancellationToken)
    {
        if (!SecretValue.IsValid(value)) return null;
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var token = await db.RefreshTokens.Include(x => x.Session).ThenInclude(x => x.User)
            .SingleOrDefaultAsync(x => x.Hash == SecretValue.Hash(value!), cancellationToken);
        var now = clock.GetUtcNow();
        if (token is null || token.ExpiresAtUtc <= now) return null;
        var session = token.Session;
        if (token.UsedAtUtc is not null)
        {
            session.RevokedAtUtc ??= now;
            await audit.RecordAsync(new("Security", SessionsModule, "RefreshReuse", 401, session.UserId, session.Id, SessionEvent), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        if (!IsActive(session, now)) return null;
        token.UsedAtUtc = now;
        session.LastSeenAtUtc = now;
        var grant = Rotate(session);
        context.EstablishActor(session.UserId, session.Id);
        await audit.RecordAsync(new(SessionEvent, SessionsModule, "Refreshed", 200, session.UserId, session.Id, SessionEvent), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return grant;
    }

    public async Task<bool> ValidateAsync(Guid user, Guid sessionId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var session = await db.UserSessions.AsNoTracking().Include(x => x.User)
            .SingleOrDefaultAsync(x => x.Id == sessionId && x.UserId == user, cancellationToken);
        if (session is null || !IsActive(session, now)) return false;

        if (session.LastSeenAtUtc < now.AddSeconds(-15))
        {
            var idle = now.AddMinutes(-Settings.IdleMinutes);
            var updated = await db.UserSessions.Where(x => x.Id == sessionId && x.RevokedAtUtc == null &&
                    x.ExpiresAtUtc > now && x.LastSeenAtUtc > idle && x.User.IsActive && x.SecurityStamp == x.User.SecurityStamp)
                .ExecuteUpdateAsync(change => change.SetProperty(x => x.LastSeenAtUtc,
                    x => x.LastSeenAtUtc > now ? x.LastSeenAtUtc : now), cancellationToken);
            return updated == 1;
        }

        return true;
    }

    public Task RevokeAllForUserAsync(Guid user, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return db.UserSessions.Where(x => x.UserId == user && x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(change => change.SetProperty(x => x.RevokedAtUtc, now), cancellationToken);
    }

    internal async Task KeepEnrollmentSessionAsync(CmmcUser user, Guid sessionId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var active = db.UserSessions.Where(x => x.UserId == user.Id && x.RevokedAtUtc == null);
        var updated = await active.Where(x => x.Id == sessionId && x.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(change => change.SetProperty(x => x.SecurityStamp, user.SecurityStamp!), cancellationToken);
        if (updated != 1) throw new SecurityOperationException(401, "La sesión de configuración expiró.");
        await active.Where(x => x.Id != sessionId)
            .ExecuteUpdateAsync(change => change.SetProperty(x => x.RevokedAtUtc, now), cancellationToken);
    }

    public async Task LogoutAsync(Guid user, Guid current, bool all, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        if (all)
        {
            await RevokeAllForUserAsync(user, cancellationToken);
        }
        else
        {
            var now = clock.GetUtcNow();
            await db.UserSessions.Where(x => x.Id == current && x.UserId == user && x.RevokedAtUtc == null)
                .ExecuteUpdateAsync(change => change.SetProperty(x => x.RevokedAtUtc, now), cancellationToken);
        }

        await audit.RecordAsync(new(SessionEvent, "Authentication", all ? "LogoutAll" : "Logout", 204, user, current, SessionEvent), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<Page<SessionSummary>> ListAsync(Guid actor, Guid current, Guid target, int offset, int limit, CancellationToken cancellationToken)
    {
        var scope = await ScopeAsync(actor, target, false, cancellationToken);
        var now = clock.GetUtcNow();
        var idle = now.AddMinutes(-Settings.IdleMinutes);
        var rows = db.UserSessions.AsNoTracking().Where(x => x.UserId == target && x.RevokedAtUtc == null &&
            x.ExpiresAtUtc > now && x.LastSeenAtUtc > idle && x.User.IsActive && x.User.SecurityStamp == x.SecurityStamp);
        offset = Math.Max(offset, 0);
        limit = Math.Clamp(limit, 1, 100);
        var count = await rows.CountAsync(cancellationToken);
        var result = await rows.OrderByDescending(x => x.LastSeenAtUtc).ThenBy(x => x.Id).Skip(offset).Take(limit)
            .Select(x => new SessionSummary(x.Id, x.UserId, x.CreatedAtUtc, x.LastSeenAtUtc, x.ExpiresAtUtc, x.Remembered, x.Id == current))
            .ToArrayAsync(cancellationToken);
        await audit.RecordAsync(new("Access", SessionsModule, "Read", 200, scope), cancellationToken);
        return new(result, count, offset, limit);
    }

    public async Task RevokeAsync(Guid actor, Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var session = await db.UserSessions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new SecurityOperationException(404, "Sesión no disponible.");
        await ScopeAsync(actor, session.UserId, true, cancellationToken);
        session.RevokedAtUtc ??= clock.GetUtcNow();
        await audit.RecordAsync(new(SessionEvent, SessionsModule, "Revoked", 204, session.UserId, session.Id, SessionEvent), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Guid> ScopeAsync(Guid actor, Guid target, bool revoke, CancellationToken cancellationToken)
    {
        var scope = await directory.FindAsync(actor, cancellationToken)
            ?? throw new SecurityOperationException(401, "Autenticación requerida.");
        var own = revoke ? PermissionCatalog.SessionsRevokeOwn : PermissionCatalog.SessionsReadOwn;
        var branch = revoke ? PermissionCatalog.SessionsRevokeHierarchy : PermissionCatalog.SessionsReadHierarchy;
        var all = revoke ? PermissionCatalog.SessionsRevokeAll : PermissionCatalog.SessionsReadAll;
        if (scope.Allows(all) || actor == target && scope.Allows(own)) return target;
        if (actor != target && scope.Allows(branch))
        {
            var tree = await directory.GraphAsync(cancellationToken);
            if (tree.Descendants(actor).Any(x => x.Id == target && x.Level > scope.Level)) return target;
        }

        throw new SecurityOperationException(404, "Sesión no disponible.");
    }

    private bool IsActive(UserSession session, DateTimeOffset now) =>
        session.RevokedAtUtc is null && session.ExpiresAtUtc > now &&
        session.LastSeenAtUtc > now.AddMinutes(-Settings.IdleMinutes) && session.User.IsActive &&
        session.User.SecurityStamp == session.SecurityStamp;

    private SessionGrant Rotate(UserSession session)
    {
        var secret = SecretValue.Create();
        db.RefreshTokens.Add(new RefreshToken { Hash = SecretValue.Hash(secret), SessionId = session.Id, ExpiresAtUtc = session.ExpiresAtUtc });
        return new(session.UserId, session.Id, secret, session.ExpiresAtUtc, session.Remembered, session.User.MustChangePassword);
    }
}

internal static class SecretValue
{
    public static string Create() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    public static bool IsValid(string? value) => value is { Length: 43 } &&
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(value)));
}
