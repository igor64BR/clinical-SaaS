using System.Security.Cryptography;
using System.Text;
using Clinical.Identity.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Clinical.Identity.Authentication;

internal enum RefreshOutcome
{
    Rotated,
    Invalid,
    ReuseDetected,
}

internal sealed record RefreshRotation(RefreshOutcome Outcome, RefreshToken? Previous = null);

/// <summary>Opaque rotating refresh tokens. Only the SHA-256 hash is stored; reuse revokes the whole family.</summary>
internal sealed class RefreshTokenStore(IdentityDbContext db, IOptions<JwtOptions> options, TimeProvider clock)
{
    public static string Hash(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    /// <summary>Starts a session (new family) limited by the absolute lifetime.</summary>
    public Task<string> StartFamilyAsync(Guid userId, Guid? tenantId, Guid? unitId, CancellationToken cancellationToken)
    {
        var familyExpires = clock.GetUtcNow().AddDays(options.Value.RefreshAbsoluteDays);
        return InsertAsync(Guid.NewGuid(), userId, tenantId, unitId, familyExpires, cancellationToken);
    }

    public Task<Guid?> FamilyOfAsync(string rawToken, CancellationToken cancellationToken)
    {
        var hash = Hash(rawToken);
        return db.RefreshTokens.AsNoTracking()
            .Where(t => t.TokenHash == hash)
            .Select(t => (Guid?)t.FamilyId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Consumes a refresh token once. A second use of the same token, or a lost race, revokes the family.
    /// The single conditional UPDATE (<c>used_at IS NULL</c>) is the atomic claim.
    /// </summary>
    public async Task<RefreshRotation> ClaimAsync(string rawToken, CancellationToken cancellationToken)
    {
        var hash = Hash(rawToken);
        var current = await db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (current is null || current.RevokedAt is not null)
        {
            return new RefreshRotation(RefreshOutcome.Invalid);
        }

        var now = clock.GetUtcNow();
        if (current.UsedAt is not null)
        {
            await RevokeFamilyAsync(current.FamilyId, cancellationToken);
            return new RefreshRotation(RefreshOutcome.ReuseDetected);
        }

        if (now >= current.ExpiresAt || now >= current.FamilyExpiresAt)
        {
            return new RefreshRotation(RefreshOutcome.Invalid);
        }

        var claimed = await db.RefreshTokens
            .Where(t => t.Id == current.Id && t.UsedAt == null && t.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.UsedAt, now), cancellationToken);
        if (claimed == 0)
        {
            await RevokeFamilyAsync(current.FamilyId, cancellationToken);
            return new RefreshRotation(RefreshOutcome.ReuseDetected);
        }

        return new RefreshRotation(RefreshOutcome.Rotated, current);
    }

    /// <summary>
    /// New token in the family of a claimed one. Keeps the absolute limit of the session.
    /// A concurrent loser may revoke the family before this insert lands; re-checking after the insert
    /// guarantees the new token never outlives a revoked family (a revoke after the check already covers it).
    /// </summary>
    public async Task<string> IssueNextAsync(RefreshToken previous, Guid? tenantId, Guid? unitId, CancellationToken cancellationToken)
    {
        var next = await InsertAsync(previous.FamilyId, previous.UserId, tenantId, unitId, previous.FamilyExpiresAt, cancellationToken);
        var familyRevoked = await db.RefreshTokens.AsNoTracking()
            .AnyAsync(t => t.FamilyId == previous.FamilyId && t.RevokedAt != null, cancellationToken);
        if (familyRevoked)
        {
            await RevokeFamilyAsync(previous.FamilyId, cancellationToken);
        }

        return next;
    }

    /// <summary>Reissues the refresh token of a live session (org or unit switch) in the same family.</summary>
    public async Task<string?> ReissueInFamilyAsync(
        Guid familyId,
        Guid userId,
        Guid? tenantId,
        Guid? unitId,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var latest = await db.RefreshTokens.AsNoTracking()
            .Where(t => t.FamilyId == familyId && t.UserId == userId && t.RevokedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (latest is null || now >= latest.FamilyExpiresAt)
        {
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.UsedAt == null && t.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.UsedAt, now), cancellationToken);
        var next = await InsertAsync(familyId, userId, tenantId, unitId, latest.FamilyExpiresAt, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (await db.RefreshTokens.AsNoTracking().AnyAsync(t => t.FamilyId == familyId && t.RevokedAt != null, cancellationToken))
        {
            await RevokeFamilyAsync(familyId, cancellationToken);
            return null;
        }

        return next;
    }

    public async Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    public async Task RevokeAllOfUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    private async Task<string> InsertAsync(
        Guid familyId,
        Guid userId,
        Guid? tenantId,
        Guid? unitId,
        DateTimeOffset familyExpiresAt,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var sliding = now.AddDays(options.Value.RefreshSlidingDays);
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            UserId = userId,
            TokenHash = Hash(raw),
            TenantId = tenantId,
            UnitId = unitId,
            ExpiresAt = sliding < familyExpiresAt ? sliding : familyExpiresAt,
            FamilyExpiresAt = familyExpiresAt,
            CreatedAt = now,
        });
        await db.SaveChangesAsync(cancellationToken);
        return raw;
    }
}
