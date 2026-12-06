using System.Diagnostics;
using System.Threading.Channels;
using CMMC.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CMMC.Infrastructure.Security;

internal sealed class MailJob(IdentityEmailKind kind, Guid? userId, string? address, AuditContext context, DateTimeOffset queuedAt)
{
    public IdentityEmailKind Kind { get; } = kind;
    public Guid? UserId { get; } = userId;
    public string? Address { get; } = address;
    public AuditContext Context { get; } = context;
    public DateTimeOffset QueuedAt { get; } = queuedAt;
}

public sealed class MailDeliveryQueue(IServiceScopeFactory scopes, ILogger<MailDeliveryQueue> logger) : BackgroundService
{
    private readonly Channel<MailJob> pending = Channel.CreateBounded<MailJob>(new BoundedChannelOptions(64)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.Wait,
    });

    internal bool TryEnqueue(MailJob job) => pending.Writer.TryWrite(job);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in pending.Reader.ReadAllAsync(stoppingToken))
        {
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<MailDelivery>().DeliverAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception error)
            {
                LogFailure(job, error.GetType());
                await scope.ServiceProvider.GetRequiredService<MailActivity>()
                    .RecordAsync(job.Kind, "ProcessingFailure", 500, job.UserId, job.Context, stoppingToken);
            }
        }
    }

    private void LogFailure(MailJob job, Type errorType) =>
        logger.LogError("Mail processing failed for {Kind} correlation {CorrelationId}. Error type {ErrorType}",
            job.Kind, job.Context.CorrelationId, errorType.Name);
}

internal sealed class MailDelivery(UserManager<CmmcUser> users, IEmailTransport transport, MailActivity activity,
    IOptions<IdentityMailOptions> options, TimeProvider clock, ILogger<MailDelivery> logger)
{
    internal async Task DeliverAsync(MailJob job, CancellationToken cancellationToken)
    {
        var user = job.UserId is Guid id
            ? await users.FindByIdAsync(id.ToString())
            : await users.FindByEmailAsync(job.Address!);
        if (user is null) return;

        var recipient = Recipient(job, user);
        if (recipient is null) return;

        if (clock.GetUtcNow() - job.QueuedAt >= TimeSpan.FromMinutes(5))
        {
            await activity.RecordAsync(job.Kind, "ExpiredInQueue", 503, user.Id, job.Context, cancellationToken);
            return;
        }

        if (options.Value.GetFrontendOrigin() is not { } origin)
        {
            await activity.RecordAsync(job.Kind, "Unavailable", 503, user.Id, job.Context, cancellationToken);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        var link = await LinkAsync(job.Kind, user, origin);
        var content = IdentityEmailTemplate.Render(job.Kind, recipient, origin, link);
        var result = await transport.SendAsync(content, cancellationToken);
        var context = job.Context with { DurationMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds };
        if (result.Status != EmailDeliveryStatus.Accepted)
        {
            logger.LogWarning("SMTP outcome {Outcome} for {Kind} correlation {CorrelationId}, code {SmtpStatus}, attempts {Attempts}",
                result.Status, job.Kind, context.CorrelationId, result.SmtpStatus, result.Attempts);
        }

        await activity.RecordAsync(job.Kind, result.Status.ToString(),
            result.Status == EmailDeliveryStatus.Accepted ? 202 : 503, user.Id, context, cancellationToken);
    }

    private static string? Recipient(MailJob job, CmmcUser user) => (job.Kind, user) switch
    {
        (IdentityEmailKind.Confirmation, { IsActive: true, EmailConfirmed: false }) => user.Email,
        (IdentityEmailKind.SecurityChanged, _) when job.Address is not null => job.Address,
        (IdentityEmailKind.SecurityChanged, { EmailConfirmed: true }) => user.Email,
        (IdentityEmailKind.Recovery or IdentityEmailKind.Welcome or IdentityEmailKind.PasswordChanged,
            { IsActive: true, EmailConfirmed: true }) => user.Email,
        _ => null,
    };

    private async Task<string?> LinkAsync(IdentityEmailKind kind, CmmcUser user, Uri origin)
    {
        switch (kind)
        {
            case IdentityEmailKind.Confirmation:
                return BuildLink(origin, "/confirmar-correo", user.Id, await users.GenerateEmailConfirmationTokenAsync(user));
            case IdentityEmailKind.Recovery:
                return BuildLink(origin, "/restablecer", user.Id, await users.GeneratePasswordResetTokenAsync(user));
            default:
                return null;
        }
    }

    private static string BuildLink(Uri origin, string path, Guid id, string token) =>
        $"{new Uri(origin, path).AbsoluteUri}#userId={id:D}&token={Uri.EscapeDataString(token)}";
}

public sealed class MailActivity(IAuditService audit, ILogger<MailActivity> logger)
{
    internal async Task RecordAsync(IdentityEmailKind kind, string result, int status, Guid? id, AuditContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            await audit.RecordAsync(new("Notification", "Email", $"{kind}.{result}", status, id), cancellationToken, context);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            LogFailure(kind, result, context.CorrelationId, error.GetType());
        }
    }

    private void LogFailure(IdentityEmailKind kind, string result, string correlationId, Type errorType) =>
        logger.LogError("Mail audit failed for {Kind} outcome {Outcome} correlation {CorrelationId}. Error type {ErrorType}",
            kind, result, correlationId, errorType.Name);
}
