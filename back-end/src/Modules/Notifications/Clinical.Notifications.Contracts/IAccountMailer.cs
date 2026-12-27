namespace Clinical.Notifications.Contracts;

/// <summary>
/// Account e-mails that have no tenant (so no outbox row): sent straight away by the caller, which runs in the background.
/// Implementations never log the address or the token.
/// </summary>
public interface IAccountMailer
{
    /// <summary>Sends the password reset link. The raw token goes only into the e-mail body.</summary>
    Task SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken);
}
