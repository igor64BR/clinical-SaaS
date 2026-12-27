using Clinical.Notifications.Contracts;
using Clinical.Notifications.Delivery;
using Microsoft.Extensions.Options;

namespace Clinical.Notifications.Email;

/// <summary>Sends tenant-less account e-mails through the e-mail port.</summary>
internal sealed class AccountMailer(IEmailSender sender, IOptions<DispatcherOptions> options) : IAccountMailer
{
    public Task SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken)
    {
        var link = $"{options.Value.AppBaseUrl.TrimEnd('/')}/redefinir-senha?token={Uri.EscapeDataString(token)}";
        var rendered = NotificationTemplates.RenderPasswordReset(link);
        return sender.SendAsync(new EmailMessage(email, rendered.Subject, rendered.Html, rendered.Text), cancellationToken);
    }
}
