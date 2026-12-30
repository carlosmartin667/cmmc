using System.Diagnostics;
using System.Security.Claims;
using CMMC.Application.Security;
using CMMC.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace CMMC.API.Security;

internal static class RequestSecurity
{
    public const string ActiveAccount = "ActiveAccount";
    public const string RefreshCookie = "__Secure-CmmcRefresh";

    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("sub"), out var id) ? id : throw new SecurityOperationException(401, "Autenticación requerida.");

    public static Guid SessionId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("sid"), out var id) ? id : throw new SecurityOperationException(401, "Autenticación requerida.");

    public static bool CookieOperationAllowed(HttpContext http, IOptions<FrontendOptions> frontend)
    {
        if (!http.Request.IsHttps || http.Request.Headers["X-CMMC-CSRF"] != "1" ||
            !Uri.TryCreate(http.Request.Headers.Origin, UriKind.Absolute, out var origin) || origin.Scheme != "https" ||
            !string.Equals(origin.GetLeftPart(UriPartial.Authority), http.Request.Headers.Origin, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var candidate = origin.GetLeftPart(UriPartial.Authority);
        return candidate.Equals($"https://{http.Request.Host}", StringComparison.OrdinalIgnoreCase)
            || frontend.Value.AllowedOrigins.Contains(candidate, StringComparer.OrdinalIgnoreCase);
    }

    public static CookieOptions CookieOptions(DateTimeOffset? expires = null) => new()
    {
        Path = "/api/auth",
        Secure = true,
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Expires = expires,
        IsEssential = true,
    };
}

internal sealed record PermissionRequirement(string Name) : IAuthorizationRequirement;

internal sealed class PermissionHandler(SecurityDirectory directory) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (!Guid.TryParse(context.User.FindFirstValue("sub"), out var actor)) return;
        var token = (context.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;
        var scope = await directory.FindAsync(actor, token);
        if (scope is { MustChangePassword: false } && (requirement.Name == RequestSecurity.ActiveAccount || scope.Allows(requirement.Name)))
        {
            context.Succeed(requirement);
        }
    }
}

internal sealed class RequestAuditContext(IHttpContextAccessor http) : IAuditContextAccessor
{
    private readonly long started = Stopwatch.GetTimestamp();
    private Guid? user;
    private Guid? session;

    public AuditContext Current
    {
        get
        {
            var context = http.HttpContext;
            var principal = context?.User;
            var id = principal?.Identity?.IsAuthenticated == true && Guid.TryParse(principal.FindFirstValue("sub"), out var authenticated)
                ? authenticated : (Guid?)null;
            var sid = id.HasValue && Guid.TryParse(principal!.FindFirstValue("sid"), out var tokenSession) ? tokenSession : (Guid?)null;
            return new(user ?? id, session ?? sid, Activity.Current?.TraceId.ToString() ?? context?.TraceIdentifier ?? Guid.NewGuid().ToString("N"),
                context?.Request.Method, (context?.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText,
                context?.Connection.RemoteIpAddress?.ToString(), CleanAgent(context?.Request.Headers.UserAgent.ToString()),
                (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    public void EstablishActor(Guid userId, Guid sessionId)
    {
        user = userId;
        session = sessionId;
    }

    private static string? CleanAgent(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        var product = value.Split([' ', '(', ';', '/'], 2)[0];
        return new string(product.Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_').Take(32).ToArray());
    }
}
