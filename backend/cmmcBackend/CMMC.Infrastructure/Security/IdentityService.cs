using CMMC.Application.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

public sealed record LoginOutcome(SessionGrant? Session, string? Challenge);

public sealed class IdentityService(CmmcDbContext db, UserManager<CmmcUser> users, SessionService sessions,
    SecurityWrite securityWrite, IAuditService audit, PasswordTiming timing, TimeProvider clock)
{
    private const string Authentication = "Authentication";

    public async Task<LoginOutcome> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var input = request.Login.Trim();
        var user = input.Contains('@') ? await users.FindByEmailAsync(input) : await users.FindByNameAsync(input);
        if (user is null || !user.IsActive || await users.IsLockedOutAsync(user))
        {
            timing.Verify(request.Password);
            await RejectAsync("LoginFailed", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(null, null);
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await RegisterFailedAttemptAsync(user, "LoginFailed", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(null, null);
        }

        if (await users.GetTwoFactorEnabledAsync(user))
        {
            var challenge = SecretValue.Create();
            var now = clock.GetUtcNow();
            await db.LoginChallenges.Where(x => x.ExpiresAtUtc <= now).ExecuteDeleteAsync(cancellationToken);
            db.LoginChallenges.Add(new LoginChallenge
            {
                Hash = SecretValue.Hash(challenge),
                UserId = user.Id,
                SecurityStamp = user.SecurityStamp!,
                ExpiresAtUtc = now.AddMinutes(5),
                Remembered = request.Remember,
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(null, challenge);
        }

        var grant = await FinishLoginAsync(user, request.Remember, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(grant, null);
    }

    public async Task<SessionGrant?> VerifyLoginAsync(VerifyRequest request, CancellationToken cancellationToken)
    {
        if (!SecretValue.IsValid(request.Challenge)) return null;
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var challenge = await db.LoginChallenges.FindAsync([SecretValue.Hash(request.Challenge!)], cancellationToken);
        var user = challenge is null ? null : await users.FindByIdAsync(challenge.UserId.ToString());
        if (challenge is null || user is null || !user.IsActive || !user.TwoFactorEnabled ||
            challenge.ExpiresAtUtc <= clock.GetUtcNow() || challenge.SecurityStamp != user.SecurityStamp || await users.IsLockedOutAsync(user))
        {
            await RejectAsync("TwoFactorFailed", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var valid = request.Recovery
            ? (await users.RedeemTwoFactorRecoveryCodeAsync(user, request.Code.Trim())).Succeeded
            : await VerifyAuthenticatorAsync(user, request.Code);
        if (!valid)
        {
            await RegisterFailedAttemptAsync(user, "TwoFactorFailed", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        db.LoginChallenges.Remove(challenge);
        var grant = await FinishLoginAsync(user, challenge.Remembered, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return grant;
    }

    public async Task ChangePasswordAsync(Guid id, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var user = await UserAsync(id);
        DemandIdentity(await users.ChangePasswordAsync(user, request.CurrentPassword, request.Password));
        user.MustChangePassword = false;
        await SecretChangedAsync(user, "PasswordChanged", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var user = await UserAsync(request.UserId, 400);
        DemandIdentity(await users.ResetPasswordAsync(user, request.Token, request.Password));
        user.MustChangePassword = false;
        await SecretChangedAsync(user, "PasswordReset", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<bool> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var user = await UserAsync(request.UserId, 400);
        var firstConfirmation = !user.EmailConfirmed;
        DemandIdentity(await users.ConfirmEmailAsync(user, request.Token));
        await audit.RecordAsync(new(Authentication, Authentication, "EmailConfirmed", 204, user.Id), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return firstConfirmation;
    }

    public async Task<AuthenticatorSetup> SetupAuthenticatorAsync(Guid id, Guid sessionId, string password, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var user = await ProveAsync(id, password);
        if (user.TwoFactorEnabled) throw new SecurityOperationException(409, "El segundo factor ya está activo.");
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (key is null)
        {
            DemandIdentity(await users.ResetAuthenticatorKeyAsync(user));
            key = await users.GetAuthenticatorKeyAsync(user) ?? throw new InvalidOperationException("Missing authenticator key");
            await sessions.KeepEnrollmentSessionAsync(user, sessionId, cancellationToken);
        }

        await audit.RecordAsync(new(Authentication, Authentication, "TwoFactorSetup", 200, id), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(key, $"otpauth://totp/CMMC:{Uri.EscapeDataString(user.UserName!)}?secret={Uri.EscapeDataString(key)}&issuer=CMMC&digits=6");
    }

    public async Task<RecoveryCodes> EnableAuthenticatorAsync(Guid id, PasswordProof proof, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var user = await ProveAsync(id, proof.Password);
        if (user.TwoFactorEnabled || !await VerifyAuthenticatorAsync(user, proof.Code))
        {
            throw new SecurityOperationException(400, "Código de verificación inválido.");
        }

        DemandIdentity(await users.SetTwoFactorEnabledAsync(user, true));
        var codes = await GenerateCodesAsync(user);
        await SecretChangedAsync(user, "TwoFactorEnabled", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return codes;
    }

    public async Task DisableAuthenticatorAsync(Guid id, PasswordProof proof, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var user = await ProveFactorAsync(id, proof);
        DemandIdentity(await users.SetTwoFactorEnabledAsync(user, false));
        DemandIdentity(await users.ResetAuthenticatorKeyAsync(user));
        await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 0);
        await SecretChangedAsync(user, "TwoFactorDisabled", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<RecoveryCodes> RenewRecoveryCodesAsync(Guid id, PasswordProof proof, CancellationToken cancellationToken)
    {
        await using var transaction = await securityWrite.BeginAsync(cancellationToken);
        var user = await ProveFactorAsync(id, proof);
        var codes = await GenerateCodesAsync(user);
        await SecretChangedAsync(user, "RecoveryCodesRenewed", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return codes;
    }

    internal static void DemandIdentity(IdentityResult outcome)
    {
        if (!outcome.Succeeded) throw new SecurityOperationException(400, "La operación no es válida o la contraseña no cumple la política.");
    }

    private async Task<SessionGrant> FinishLoginAsync(CmmcUser user, bool remember, CancellationToken cancellationToken)
    {
        DemandIdentity(await users.ResetAccessFailedCountAsync(user));
        user.LastLoginAtUtc = clock.GetUtcNow();
        DemandIdentity(await users.UpdateAsync(user));
        var grant = await sessions.OpenAsync(user, remember, cancellationToken);
        await audit.RecordAsync(new(Authentication, Authentication, "Login", 200, user.Id), cancellationToken);
        return grant;
    }

    private async Task RegisterFailedAttemptAsync(CmmcUser user, string action, CancellationToken cancellationToken)
    {
        DemandIdentity(await users.AccessFailedAsync(user));
        await RejectAsync(action, cancellationToken);
        if (await users.IsLockedOutAsync(user))
        {
            await sessions.RevokeAllForUserAsync(user.Id, cancellationToken);
            await audit.RecordAsync(new("Security", Authentication, "AccountLocked", 423, user.Id), cancellationToken);
        }
    }

    private Task RejectAsync(string action, CancellationToken cancellationToken) =>
        audit.RecordAsync(new(Authentication, Authentication, action, 401), cancellationToken);

    private async Task<CmmcUser> ProveFactorAsync(Guid id, PasswordProof proof)
    {
        var user = await ProveAsync(id, proof.Password);
        if (!user.TwoFactorEnabled || !await VerifyAuthenticatorAsync(user, proof.Code))
        {
            throw new SecurityOperationException(400, "Código de verificación inválido.");
        }

        return user;
    }

    private async Task<CmmcUser> ProveAsync(Guid id, string password)
    {
        var user = await UserAsync(id);
        if (user.MustChangePassword || !await users.CheckPasswordAsync(user, password))
        {
            throw new SecurityOperationException(403, "No se pudo validar la operación.");
        }

        return user;
    }

    private async Task<CmmcUser> UserAsync(Guid id, int status = 401) =>
        await users.FindByIdAsync(id.ToString()) is { IsActive: true } user
            ? user
            : throw new SecurityOperationException(status, "La operación no está disponible.");

    private Task<bool> VerifyAuthenticatorAsync(CmmcUser user, string code) =>
        users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code.Replace(" ", "").Replace("-", ""));

    private async Task<RecoveryCodes> GenerateCodesAsync(CmmcUser user) =>
        new((await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10) ?? throw new InvalidOperationException("Missing recovery codes")).ToArray());

    private async Task SecretChangedAsync(CmmcUser user, string action, CancellationToken cancellationToken)
    {
        user.UpdatedAtUtc = clock.GetUtcNow();
        DemandIdentity(await users.UpdateSecurityStampAsync(user));
        await sessions.RevokeAllForUserAsync(user.Id, cancellationToken);
        await audit.RecordAsync(new(Authentication, Authentication, action, 204, user.Id), cancellationToken);
    }
}
