using System.Net;
using System.Net.Mail;
using CMMC.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CMMC.Infrastructure.Security;

public sealed class IdentityMailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? From { get; set; }
    public string? User { get; set; }
    public string? Password { get; set; }
    public string? FrontendOrigin { get; set; }
}

public sealed class IdentityMail(IOptions<IdentityMailOptions> configuration, UserManager<CmmcUser> users, IAuditService audit,
    ILogger<IdentityMail> logger)
{
    private const string Authentication = "Authentication";

    public async Task SendRecoveryAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        var delivered = user is { IsActive: true, EmailConfirmed: true } &&
            await SendAsync(user, true, await users.GeneratePasswordResetTokenAsync(user), cancellationToken);
        await audit.RecordAsync(new(Authentication, Authentication, delivered ? "RecoverySent" : "RecoveryRequested", 202), cancellationToken);
    }

    public async Task ResendConfirmationAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await users.FindByIdAsync(id.ToString()) is not { IsActive: true } user)
        {
            throw new SecurityOperationException(401, "Autenticación requerida.");
        }

        if (!user.EmailConfirmed && !await SendAsync(user, false, await users.GenerateEmailConfirmationTokenAsync(user), cancellationToken))
        {
            throw new SecurityOperationException(503, "El servicio de correo no está disponible.");
        }

        await audit.RecordAsync(new(Authentication, Authentication, "ConfirmationRequested", 202, id), cancellationToken);
    }

    private async Task<bool> SendAsync(CmmcUser user, bool reset, string token, CancellationToken cancellationToken)
    {
        var options = configuration.Value;
        if (string.IsNullOrWhiteSpace(options.Host) || string.IsNullOrWhiteSpace(options.From) ||
            !Uri.TryCreate(options.FrontendOrigin, UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps)
        {
            logger.LogInformation("Identity mail unavailable. Configure a TLS SMTP relay and an HTTPS application origin");
            return false;
        }

        var destination = new Uri(origin, reset ? "/restablecer" : "/confirmar-correo").AbsoluteUri;
        var link = $"{destination}#userId={user.Id:D}&token={Uri.EscapeDataString(token)}";
        try
        {
            using var message = new MailMessage(options.From, user.Email!)
            {
                Subject = reset ? "CMMC – restablecer contraseña" : "CMMC – confirmar correo",
                Body = $"Abrí este enlace para completar la operación. Vence en 30 minutos.\n{link}",
            };
            using var smtp = new SmtpClient(options.Host, options.Port) { EnableSsl = true };
            if (!string.IsNullOrWhiteSpace(options.User))
            {
                smtp.Credentials = new NetworkCredential(options.User, options.Password);
            }

            await smtp.SendMailAsync(message, cancellationToken);
            return true;
        }
        catch (Exception error) when (error is SmtpException or InvalidOperationException or FormatException)
        {
            LogDeliveryFailure(error.GetType());
            return false;
        }
    }

    private void LogDeliveryFailure(Type errorType) =>
        logger.LogWarning("Identity mail delivery failed with error type {ErrorType}", errorType.Name);
}
