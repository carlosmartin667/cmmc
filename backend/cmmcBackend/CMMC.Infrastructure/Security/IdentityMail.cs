using CMMC.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CMMC.Infrastructure.Security;

public enum IdentityEmailKind
{
    Confirmation,
    Recovery,
    Welcome,
    PasswordChanged,
    SecurityChanged,
}

public sealed class IdentityMail(UserManager<CmmcUser> users, MailDeliveryQueue queue, IAuditContextAccessor auditContext,
    IOptions<IdentityMailOptions> options, IAuditService audit, MailActivity activity, TimeProvider clock)
{
    private const string Authentication = "Authentication";

    public async Task SendRecoveryAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await EnqueueAsync(IdentityEmailKind.Recovery, null, request.Email.Trim(), cancellationToken);
        await audit.RecordAsync(new(Authentication, Authentication, "RecoveryRequested", 202), cancellationToken);
    }

    public async Task ResendConfirmationAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await users.FindByIdAsync(id.ToString()) is not { IsActive: true } user)
        {
            throw new SecurityOperationException(401, "Autenticación requerida.");
        }

        if (!user.EmailConfirmed)
        {
            await EnqueueConfirmationAsync(id, cancellationToken);
        }

        await audit.RecordAsync(new(Authentication, Authentication, "ConfirmationRequested", 202, id), cancellationToken);
    }

    private async Task EnqueueConfirmationAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!options.Value.IsConfigured())
        {
            await activity.RecordAsync(IdentityEmailKind.Confirmation, "Unavailable", 503, id, auditContext.Current, cancellationToken);
            throw new SecurityOperationException(503, "El servicio de correo no está disponible.");
        }

        if (!await EnqueueAsync(IdentityEmailKind.Confirmation, id, null, cancellationToken))
        {
            throw new SecurityOperationException(503, "El servicio de correo está ocupado.");
        }
    }

    public Task NotifyAsync(Guid id, IdentityEmailKind kind, CancellationToken cancellationToken) =>
        EnqueueAsync(kind, id, null, cancellationToken);

    public Task NotifyPreviousEmailAsync(Guid id, string? previouslyConfirmedEmail, CancellationToken cancellationToken) =>
        previouslyConfirmedEmail is null
            ? Task.CompletedTask
            : EnqueueAsync(IdentityEmailKind.SecurityChanged, id, previouslyConfirmedEmail, cancellationToken);

    private async Task<bool> EnqueueAsync(IdentityEmailKind kind, Guid? id, string? address, CancellationToken cancellationToken)
    {
        var captured = auditContext.Current;
        if (queue.TryEnqueue(new MailJob(kind, id, address, captured, clock.GetUtcNow()))) return true;

        await activity.RecordAsync(kind, "QueueFull", 503, id, captured, cancellationToken);
        return false;
    }
}
