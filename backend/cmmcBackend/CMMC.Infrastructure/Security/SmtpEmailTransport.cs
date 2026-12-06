using System.Net;
using System.Net.Mail;
using System.Text;
using CMMC.Application.Security;
using Microsoft.Extensions.Options;

namespace CMMC.Infrastructure.Security;

public sealed class IdentityMailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? From { get; set; }
    public string FromName { get; set; } = "CMMC";
    public string? User { get; set; }
    public string? Password { get; set; }
    public string? FrontendOrigin { get; set; }

    public bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(Host) && Port is >= 1 and <= 65535 &&
        MailAddress.TryCreate(From, out var address) && address.Address == From &&
        !string.IsNullOrWhiteSpace(User) && !string.IsNullOrWhiteSpace(Password) &&
        !string.IsNullOrWhiteSpace(FromName) && !FromName.Any(char.IsControl) &&
        GetFrontendOrigin() is not null;

    public Uri? GetFrontendOrigin() =>
        Uri.TryCreate(FrontendOrigin, UriKind.Absolute, out var origin) &&
        origin.Scheme == Uri.UriSchemeHttps && origin.UserInfo.Length == 0 &&
        origin.AbsolutePath == "/" && origin.Query.Length == 0 && origin.Fragment.Length == 0
            ? origin
            : null;
}

public sealed class SmtpEmailTransport(IOptions<IdentityMailOptions> configuration, TimeProvider clock) : IEmailTransport
{
    private const int MaxAttempts = 3;

    public async Task<EmailDeliveryResult> SendAsync(EmailContent content, CancellationToken cancellationToken)
    {
        var options = configuration.Value;
        if (!options.IsConfigured()) return new(EmailDeliveryStatus.Unavailable, 0);

        var result = await AttemptAsync(options, content, 1, cancellationToken);
        for (var attempt = 2; attempt <= MaxAttempts && result.Status == EmailDeliveryStatus.RetryExhausted; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(attempt - 1), clock, cancellationToken);
            result = await AttemptAsync(options, content, attempt, cancellationToken);
        }

        return result;
    }

    private static async Task<EmailDeliveryResult> AttemptAsync(
        IdentityMailOptions options, EmailContent content, int attempt, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(options.From!, options.FromName, Encoding.UTF8),
                Subject = content.Subject,
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8,
            };
            message.To.Add(new MailAddress(content.Recipient));
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(content.Text, Encoding.UTF8, "text/plain"));
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(content.Html, Encoding.UTF8, "text/html"));

            using var smtp = new SmtpClient(options.Host!, options.Port)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(options.User, options.Password),
            };

            await smtp.SendMailAsync(message, deadline.Token);
            return new(EmailDeliveryStatus.Accepted, attempt);
        }
        catch (SmtpException error)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (deadline.IsCancellationRequested) return new(EmailDeliveryStatus.Indeterminate, attempt);

            var code = (int)error.StatusCode;
            return new(Classify(code), attempt, code >= 400 ? code : null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(EmailDeliveryStatus.Indeterminate, attempt);
        }
        catch (FormatException)
        {
            return new(EmailDeliveryStatus.Rejected, attempt);
        }
    }

    private static EmailDeliveryStatus Classify(int code) => code switch
    {
        421 or 450 or 451 or 452 or 454 => EmailDeliveryStatus.RetryExhausted,
        >= 400 => EmailDeliveryStatus.Rejected,
        _ => EmailDeliveryStatus.Indeterminate,
    };
}
