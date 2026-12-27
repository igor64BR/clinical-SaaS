using System.Security.Cryptography;
using System.Threading.Channels;
using System.Threading.RateLimiting;
using Clinical.Identity.Authentication;
using Clinical.Identity.Persistence;
using Clinical.Notifications.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Clinical.Identity.Recovery;

/// <summary>
/// In-memory hand-off between the request and the worker. The request only enqueues, so its work and timing do not depend on
/// the account existing. A restart loses pending items: the user asks again (30 minute token, rate limited).
/// </summary>
internal sealed class PasswordResetQueue
{
    private readonly Channel<string> _channel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    public ChannelReader<string> Reader => _channel.Reader;

    public void Enqueue(string email) => _channel.Writer.TryWrite(email);
}

/// <summary>Per-address limit of reset requests (5 per 15 minutes). Over the limit the request is dropped silently, still 202.</summary>
internal sealed class PasswordResetThrottle(IConfiguration configuration) : IDisposable
{
    public const int DefaultPerWindow = 5;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(email =>
        RateLimitPartition.GetFixedWindowLimiter(email, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = configuration.GetValue("RateLimiting:ForgotPerEmailWindow", DefaultPerWindow),
            Window = Window,
            QueueLimit = 0,
        }));

    public bool TryAcquire(string normalizedEmail) =>
        _limiter.AttemptAcquire(Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalizedEmail)))).IsAcquired;

    public void Dispose() => _limiter.Dispose();
}

internal sealed partial class PasswordResetWorker(PasswordResetQueue queue, IServiceScopeFactory scopes, ILogger<PasswordResetWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<PasswordResetService>().IssueAndSendAsync(email, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Type name only: messages of SMTP or database errors can echo the address.
                LogFailed(ex.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Password reset e-mail failed ({Error})")]
    private partial void LogFailed(string error);
}

internal enum ResetOutcome
{
    Reset,
    InvalidToken,
    WeakPassword,
}

internal sealed record ResetResult(ResetOutcome Outcome, IReadOnlyList<string> Errors);

internal sealed class PasswordResetService(
    IdentityDbContext db,
    UserManager<AppUser> users,
    RefreshTokenStore refreshTokens,
    IAccountMailer mailer,
    TimeProvider clock)
{
    public const int ValidMinutes = 30;

    public static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Creates the token of an existing account (older open tokens die) and mails the link. Unknown address: nothing happens.</summary>
    public async Task IssueAndSendAsync(string email, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        if (user?.Email is not { } address)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var raw = NewToken();
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await db.PasswordResetTokens
                .Where(t => t.UserId == user.Id && t.UsedAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(t => t.UsedAt, now), cancellationToken);
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                TokenHash = RefreshTokenStore.Hash(raw),
                ExpiresAt = now.AddMinutes(ValidMinutes),
                CreatedAt = now,
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await mailer.SendPasswordResetAsync(address, raw, cancellationToken);
    }

    public async Task<ResetResult> ResetAsync(string token, string newPassword, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var hash = RefreshTokenStore.Hash(token);
        var row = await db.PasswordResetTokens.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UsedAt == null && t.ExpiresAt > now, cancellationToken);
        var user = row is null ? null : await users.FindByIdAsync(row.UserId.ToString());
        if (row is null || user is null)
        {
            return new ResetResult(ResetOutcome.InvalidToken, []);
        }

        var errors = new List<string>();
        foreach (var validator in users.PasswordValidators)
        {
            var result = await validator.ValidateAsync(users, user, newPassword);
            errors.AddRange(result.Errors.Select(e => e.Description));
        }

        if (errors.Count > 0)
        {
            return new ResetResult(ResetOutcome.WeakPassword, errors);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // The conditional update is the atomic claim: a second request with the same token loses the race.
        var claimed = await db.PasswordResetTokens
            .Where(t => t.Id == row.Id && t.UsedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.UsedAt, now), cancellationToken);
        if (claimed == 0)
        {
            return new ResetResult(ResetOutcome.InvalidToken, []);
        }

        user.PasswordHash = users.PasswordHasher.HashPassword(user, newPassword);
        user.SecurityStamp = Guid.NewGuid().ToString();
        user.AccessFailedCount = 0;
        user.LastFailedAccessAt = null;
        user.LockoutEnd = null;
        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return new ResetResult(ResetOutcome.InvalidToken, []);
        }

        await refreshTokens.RevokeAllOfUserAsync(user.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ResetResult(ResetOutcome.Reset, []);
    }
}
