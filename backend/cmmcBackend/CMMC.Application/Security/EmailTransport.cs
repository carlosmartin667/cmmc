namespace CMMC.Application.Security;

public interface IEmailTransport
{
    Task<EmailDeliveryResult> SendAsync(EmailContent content, CancellationToken cancellationToken);
}

public sealed class EmailContent(string recipient, string subject, string text, string html)
{
    public string Recipient { get; } = recipient;
    public string Subject { get; } = subject;
    public string Text { get; } = text;
    public string Html { get; } = html;
}

public enum EmailDeliveryStatus
{
    Accepted,
    Unavailable,
    Rejected,
    RetryExhausted,
    Indeterminate,
}

public sealed record EmailDeliveryResult(EmailDeliveryStatus Status, int Attempts, int? SmtpStatus = null);
