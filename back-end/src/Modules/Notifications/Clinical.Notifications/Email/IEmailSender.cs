namespace Clinical.Notifications.Email;

/// <summary>One transactional e-mail. HTML and plain text are always sent together.</summary>
public sealed record EmailMessage(string To, string Subject, string Html, string Text);

/// <summary>E-mail port (RNF-ARQ-04). SMTP today (Mailpit in dev); Azure Communication Services later.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
