using System.ComponentModel.DataAnnotations;
using CMMC.Application.Security;
using CMMC.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace CMMC.API.Security;

internal static class AuthEndpoints
{
    public static void MapCmmcAuthentication(this WebApplication app)
    {
        var routes = app.MapGroup("/api/auth").WithTags("Autenticación").RequireRateLimiting("auth");
        MapSignIn(routes);

        routes.MapPost("/logout", (HttpContext http, IOptions<FrontendOptions> frontend, SessionService sessions, CancellationToken ct)
            => LogoutAsync(http, frontend, sessions, false, ct)).ProtectedAuth("Logout", allowInitial: true);
        routes.MapPost("/logout-all", (HttpContext http, IOptions<FrontendOptions> frontend, SessionService sessions, CancellationToken ct)
            => LogoutAsync(http, frontend, sessions, true, ct)).ProtectedAuth("LogoutAll", allowInitial: true);

        routes.MapGet("/me", async (HttpContext http, SecurityDirectory directory, IAuditService audit, CancellationToken ct) =>
        {
            var actor = http.User.UserId();
            var profile = await directory.ProfileAsync(actor, ct);
            await audit.RecordAsync(new("Access", "Authentication", "ProfileRead", 200, actor), ct);
            return profile;
        }).ProtectedAuth("Profile", allowInitial: true).Produces<UserProfile>();
        routes.MapPost("/change-password", async (ChangePasswordRequest input, HttpContext http, IdentityService identity, IdentityMail mail, CancellationToken ct) =>
        {
            var userId = http.User.UserId();
            await identity.ChangePasswordAsync(userId, input, ct);
            await mail.NotifyAsync(userId, IdentityEmailKind.PasswordChanged, ct);
            Clear(http);
            return Results.NoContent();
        }).ProtectedAuth("PasswordChange", allowInitial: true);
        routes.MapPost("/forgot-password", async (ForgotPasswordRequest input, IdentityMail mail, CancellationToken ct) =>
        {
            await mail.SendRecoveryAsync(input, ct);
            return Results.Accepted();
        }).PublicAuth("Recovery");
        routes.MapPost("/reset-password", async (ResetPasswordRequest input, IdentityService identity, IdentityMail mail, CancellationToken ct) =>
        {
            await identity.ResetPasswordAsync(input, ct);
            await mail.NotifyAsync(input.UserId, IdentityEmailKind.PasswordChanged, ct);
            return Results.NoContent();
        }).PublicAuth("PasswordReset");
        routes.MapPost("/confirm-email", async (ConfirmEmailRequest input, IdentityService identity, IdentityMail mail, CancellationToken ct) =>
        {
            if (await identity.ConfirmEmailAsync(input, ct))
            {
                await mail.NotifyAsync(input.UserId, IdentityEmailKind.Welcome, ct);
            }

            return Results.NoContent();
        }).PublicAuth("ConfirmEmail");
        routes.MapPost("/resend-confirmation", async (HttpContext http, IdentityMail mail, CancellationToken ct) =>
        {
            await mail.ResendConfirmationAsync(http.User.UserId(), ct);
            return Results.Accepted();
        }).ProtectedAuth("ResendConfirmation");

        routes.MapPost("/2fa/setup", (PasswordRequest input, HttpContext http, IdentityService identity, CancellationToken ct)
            => identity.SetupAuthenticatorAsync(http.User.UserId(), http.User.SessionId(), input.Password, ct))
            .ProtectedAuth("TwoFactorSetup").Produces<AuthenticatorSetup>();
        routes.MapPost("/2fa/enable", async (PasswordProof input, HttpContext http, IdentityService identity, IdentityMail mail, CancellationToken ct) =>
        {
            var userId = http.User.UserId();
            var codes = await identity.EnableAuthenticatorAsync(userId, input, ct);
            await mail.NotifyAsync(userId, IdentityEmailKind.SecurityChanged, ct);
            Clear(http);
            return Results.Ok(codes);
        }).ProtectedAuth("TwoFactorEnable").Produces<RecoveryCodes>();
        routes.MapPost("/2fa/disable", async (PasswordProof input, HttpContext http, IdentityService identity, IdentityMail mail, CancellationToken ct) =>
        {
            var userId = http.User.UserId();
            await identity.DisableAuthenticatorAsync(userId, input, ct);
            await mail.NotifyAsync(userId, IdentityEmailKind.SecurityChanged, ct);
            Clear(http);
            return Results.NoContent();
        }).ProtectedAuth("TwoFactorDisable");
        routes.MapPost("/2fa/recovery-codes", async (PasswordProof input, HttpContext http, IdentityService identity, IdentityMail mail, CancellationToken ct) =>
        {
            var userId = http.User.UserId();
            var codes = await identity.RenewRecoveryCodesAsync(userId, input, ct);
            await mail.NotifyAsync(userId, IdentityEmailKind.SecurityChanged, ct);
            Clear(http);
            return Results.Ok(codes);
        }).ProtectedAuth("RecoveryCodes").Produces<RecoveryCodes>();
    }

    private static void MapSignIn(RouteGroupBuilder routes)
    {
        routes.MapPost("/login", LoginAsync).PublicAuth("Login").Produces<AccessResponse>().Produces<LoginChallengeResponse>(202);
        routes.MapPost("/2fa/verify", VerifyLoginAsync).PublicAuth("TwoFactorVerify").Produces<AccessResponse>();
        routes.MapPost("/refresh", RefreshAsync).PublicAuth("Refresh").Produces<AccessResponse>();
    }

    private static async Task<IResult> LoginAsync(LoginRequest input, HttpContext http, IOptions<FrontendOptions> frontend,
        IdentityService identity, JwtTokens jwt, CancellationToken ct)
    {
        if (!RequestSecurity.CookieOperationAllowed(http, frontend)) return Results.Forbid();
        if (!jwt.IsReady) return Unavailable();
        var result = await identity.LoginAsync(input, ct);
        if (result.Session is not null) return Grant(http, jwt, result.Session);
        return result.Challenge is null ? Results.Unauthorized() : Results.Accepted(value: new LoginChallengeResponse(result.Challenge));
    }

    private static async Task<IResult> VerifyLoginAsync(VerifyRequest input, HttpContext http, IOptions<FrontendOptions> frontend,
        IdentityService identity, JwtTokens jwt, CancellationToken ct)
    {
        if (!RequestSecurity.CookieOperationAllowed(http, frontend)) return Results.Forbid();
        if (!jwt.IsReady) return Unavailable();
        var result = await identity.VerifyLoginAsync(input, ct);
        return result is null ? Results.Unauthorized() : Grant(http, jwt, result);
    }

    private static async Task<IResult> RefreshAsync(HttpContext http, IOptions<FrontendOptions> frontend,
        SessionService sessions, JwtTokens jwt, CancellationToken ct)
    {
        if (!RequestSecurity.CookieOperationAllowed(http, frontend)) return Results.Forbid();
        if (!jwt.IsReady) return Unavailable();
        var result = await sessions.RefreshAsync(http.Request.Cookies[RequestSecurity.RefreshCookie], ct);
        if (result is not null) return Grant(http, jwt, result);
        Clear(http);
        return Results.Unauthorized();
    }

    private static RouteHandlerBuilder PublicAuth(this RouteHandlerBuilder route, string action) =>
        route.WithMetadata(new SecurityEndpoint("Authentication", action)).AllowAnonymous();

    private static RouteHandlerBuilder ProtectedAuth(this RouteHandlerBuilder route, string action, bool allowInitial = false) =>
        route.WithMetadata(new SecurityEndpoint("Authentication", action))
            .RequireAuthorization(allowInitial ? [] : [RequestSecurity.ActiveAccount]);

    private static IResult Grant(HttpContext http, JwtTokens jwt, SessionGrant grant)
    {
        var response = jwt.Issue(grant);
        http.Response.Cookies.Append(RequestSecurity.RefreshCookie, grant.RefreshToken,
            RequestSecurity.CookieOptions(grant.Remembered ? grant.ExpiresAtUtc : null));
        return Results.Ok(response);
    }

    private static IResult Unavailable() => Results.Problem(statusCode: 503, title: "La firma de sesiones todavía no está configurada.");

    private static void Clear(HttpContext http) => http.Response.Cookies.Delete(RequestSecurity.RefreshCookie, RequestSecurity.CookieOptions());

    private static async Task<IResult> LogoutAsync(HttpContext http, IOptions<FrontendOptions> frontend,
        SessionService sessions, bool all, CancellationToken ct)
    {
        if (!RequestSecurity.CookieOperationAllowed(http, frontend)) return Results.Forbid();
        await sessions.LogoutAsync(http.User.UserId(), http.User.SessionId(), all, ct);
        Clear(http);
        return Results.NoContent();
    }

    internal sealed record PasswordRequest([Required, StringLength(256)] string Password);
}
