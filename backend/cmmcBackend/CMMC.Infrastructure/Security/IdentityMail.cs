using System.Net;
using System.Net.Mail;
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

public sealed class IdentityMail(IOptions<IdentityMailOptions> configuration, ILogger<IdentityMail> logger)
{
    public async Task<bool> SendAsync(CmmcUser user, bool reset, string token, CancellationToken cancellationToken)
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
            logger.LogWarning("Identity mail delivery failed with error type {ErrorType}", error.GetType().Name);
            return false;
        }
    }
}
