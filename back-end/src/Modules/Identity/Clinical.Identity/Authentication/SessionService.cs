using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.Organizations.Contracts;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Identity.Authentication;

internal sealed record SessionResult(
    string AccessToken,
    DateTimeOffset AccessExpiresAt,
    string RefreshToken,
    Guid? TenantId,
    Guid? UnitId,
    IReadOnlyList<OrganizationSummary> Organizations);

internal enum SwitchOutcome
{
    Switched,
    Denied,
    SessionEnded,
}

/// <summary>Login, refresh, organization/unit switch and logout. Tenant always comes from memberships, never from input.</summary>
internal sealed class SessionService(
    UserManager<AppUser> users,
    IPasswordHasher<AppUser> hasher,
    IdentityDbContext db,
    TenantContext tenantContext,
    IUnitDirectory units,
    IOrganizationStatus organizationStatus,
    IPatientAccountLinks patientLinks,
    AccessTokenIssuer accessTokens,
    RefreshTokenStore refreshTokens,
    TimeProvider clock)
{
    private static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);
    private static readonly AppUser DummyUser = new();
    private static readonly string DummyHash = new PasswordHasher<AppUser>().HashPassword(DummyUser, "dummy-password-for-timing");

    /// <summary>Unit of a patient link: an account linked to a patient has an organization but no unit.</summary>
    private static readonly Guid NoUnit = Guid.Empty;

    private sealed record Membership(Guid TenantId, Guid UnitId);

    public async Task<SessionResult?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            hasher.VerifyHashedPassword(DummyUser, DummyHash, password);
            return null;
        }

        if (await users.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await users.CheckPasswordAsync(user, password))
        {
            await RegisterFailureAsync(user);
            return null;
        }

        await users.ResetAccessFailedCountAsync(user);
        tenantContext.UserId = user.Id;
        var (memberships, blocked) = await LoadMembershipsAsync(user, cancellationToken);
        if (blocked)
        {
            return null; // Every organization of the user is suspended: same answer as a wrong password.
        }

        var (tenantId, unitId) = await ResolveContextAsync(memberships, null, null, cancellationToken);
        var refresh = await refreshTokens.StartFamilyAsync(user.Id, tenantId, unitId, cancellationToken);
        var familyId = (await refreshTokens.FamilyOfAsync(refresh, cancellationToken))!.Value;
        return await BuildAsync(user.Id, familyId, tenantId, unitId, refresh, memberships, cancellationToken);
    }

    public async Task<SessionResult?> RefreshAsync(string rawToken, CancellationToken cancellationToken)
    {
        var claim = await refreshTokens.ClaimAsync(rawToken, cancellationToken);
        if (claim is not { Outcome: RefreshOutcome.Rotated, Previous: { } previous })
        {
            return null;
        }

        var user = await users.FindByIdAsync(previous.UserId.ToString());
        if (user is null || await users.IsLockedOutAsync(user))
        {
            await refreshTokens.RevokeFamilyAsync(previous.FamilyId, cancellationToken);
            return null;
        }

        tenantContext.UserId = user.Id;
        var (memberships, blocked) = await LoadMembershipsAsync(user, cancellationToken);
        if (blocked)
        {
            await refreshTokens.RevokeFamilyAsync(previous.FamilyId, cancellationToken);
            return null;
        }

        var (tenantId, unitId) = await ResolveContextAsync(memberships, previous.TenantId, previous.UnitId, cancellationToken);
        var refresh = await refreshTokens.IssueNextAsync(previous, tenantId, unitId, cancellationToken);
        return await BuildAsync(user.Id, previous.FamilyId, tenantId, unitId, refresh, memberships, cancellationToken);
    }

    public async Task<(SwitchOutcome Outcome, SessionResult? Session)> SelectOrganizationAsync(
        Guid userId,
        Guid sessionId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        tenantContext.UserId = userId;
        var memberships = await MembershipsAsync(userId, cancellationToken);
        if (memberships.All(m => m.TenantId != organizationId))
        {
            return (SwitchOutcome.Denied, null);
        }

        var (tenantId, unitId) = await ResolveContextAsync(memberships, organizationId, null, cancellationToken);
        return tenantId == organizationId
            ? await ReissueAsync(userId, sessionId, tenantId, unitId, memberships, cancellationToken)
            : (SwitchOutcome.Denied, null);
    }

    public async Task<(SwitchOutcome Outcome, SessionResult? Session)> SwitchUnitAsync(
        Guid userId,
        Guid sessionId,
        Guid tenantId,
        Guid unitId,
        CancellationToken cancellationToken)
    {
        tenantContext.UserId = userId;
        var memberships = await MembershipsAsync(userId, cancellationToken);
        if (!memberships.Any(m => m.TenantId == tenantId && m.UnitId == unitId))
        {
            return (SwitchOutcome.Denied, null);
        }

        var found = await units.FindUnitsAsync(tenantId, [unitId], cancellationToken);
        return found is [{ IsActive: true }]
            ? await ReissueAsync(userId, sessionId, tenantId, unitId, memberships, cancellationToken)
            : (SwitchOutcome.Denied, null);
    }

    public async Task LogoutAsync(string rawToken, CancellationToken cancellationToken)
    {
        if (await refreshTokens.FamilyOfAsync(rawToken, cancellationToken) is { } familyId)
        {
            await refreshTokens.RevokeFamilyAsync(familyId, cancellationToken);
        }
    }

    public Task LogoutAllAsync(Guid userId, CancellationToken cancellationToken) =>
        refreshTokens.RevokeAllOfUserAsync(userId, cancellationToken);

    private async Task<(SwitchOutcome, SessionResult?)> ReissueAsync(
        Guid userId,
        Guid sessionId,
        Guid? tenantId,
        Guid? unitId,
        IReadOnlyList<Membership> memberships,
        CancellationToken cancellationToken)
    {
        var refresh = await refreshTokens.ReissueInFamilyAsync(sessionId, userId, tenantId, unitId, cancellationToken);
        return refresh is null
            ? (SwitchOutcome.SessionEnded, null)
            : (SwitchOutcome.Switched, await BuildAsync(userId, sessionId, tenantId, unitId, refresh, memberships, cancellationToken));
    }

    private async Task RegisterFailureAsync(AppUser user)
    {
        // The 5 failures must fall inside the 15 minute window: older failures are forgotten.
        if (user.LastFailedAccessAt is { } last && clock.GetUtcNow() - last > FailureWindow)
        {
            await users.ResetAccessFailedCountAsync(user);
        }

        user.LastFailedAccessAt = clock.GetUtcNow();
        await users.AccessFailedAsync(user);
    }

    private async Task<IReadOnlyList<Membership>> MembershipsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? [] : (await LoadMembershipsAsync(user, cancellationToken)).Active;
    }

    /// <summary>
    /// Memberships of organizations that are not suspended. <c>Blocked</c> when the user has memberships and all of them are in
    /// suspended organizations. The super admin is never filtered.
    /// </summary>
    private async Task<(IReadOnlyList<Membership> Active, bool Blocked)> LoadMembershipsAsync(AppUser user, CancellationToken cancellationToken)
    {
        var all = await db.UnitMemberships.AsNoTracking()
            .Where(m => m.UserId == user.Id)
            .Select(m => new Membership(m.TenantId, m.UnitId))
            .ToListAsync(cancellationToken);
        if (all.Count == 0 && !user.IsPlatformAdmin)
        {
            // No team role: the organizations come from patient records linked to the account (privacy.self).
            all = [.. (await patientLinks.FindTenantIdsAsync(user.Id, cancellationToken)).Select(tenantId => new Membership(tenantId, NoUnit))];
        }

        if (all.Count == 0 || user.IsPlatformAdmin)
        {
            return (all, false);
        }

        var suspended = await organizationStatus.FindSuspendedAsync(all.Select(m => m.TenantId).Distinct().ToList(), cancellationToken);
        if (suspended.Count == 0)
        {
            return (all, false);
        }

        var active = all.Where(m => !suspended.Contains(m.TenantId)).ToList();
        return (active, active.Count == 0);
    }

    /// <summary>Single organization enters directly; several need an explicit choice. Only active units can be active.</summary>
    private async Task<(Guid? TenantId, Guid? UnitId)> ResolveContextAsync(
        IReadOnlyList<Membership> memberships,
        Guid? preferredTenant,
        Guid? preferredUnit,
        CancellationToken cancellationToken)
    {
        var tenantIds = memberships.Select(m => m.TenantId).Distinct().ToList();
        var tenantId = preferredTenant is { } wanted && tenantIds.Contains(wanted)
            ? wanted
            : tenantIds.Count == 1 ? tenantIds[0] : (Guid?)null;
        if (tenantId is null)
        {
            return (null, null);
        }

        var unitIds = memberships.Where(m => m.TenantId == tenantId).Select(m => m.UnitId).Distinct().ToList();
        if (unitIds is [var only] && only == NoUnit)
        {
            return (tenantId, null);
        }

        var active = (await units.FindUnitsAsync(tenantId.Value, unitIds, cancellationToken))
            .Where(unit => unit.IsActive)
            .OrderBy(unit => unit.Name, StringComparer.Ordinal)
            .ThenBy(unit => unit.Id)
            .ToList();
        if (active.Count == 0)
        {
            return (null, null);
        }

        var chosen = active.FirstOrDefault(unit => unit.Id == preferredUnit) ?? active[0];
        return (tenantId, chosen.Id);
    }

    private async Task<SessionResult> BuildAsync(
        Guid userId,
        Guid familyId,
        Guid? tenantId,
        Guid? unitId,
        string refreshToken,
        IReadOnlyList<Membership> memberships,
        CancellationToken cancellationToken)
    {
        var access = accessTokens.Issue(userId, familyId, tenantId, unitId);
        var organizations = await units.FindOrganizationsAsync(
            memberships.Select(m => m.TenantId).Distinct().ToList(),
            cancellationToken);
        return new SessionResult(access.Token, access.ExpiresAt, refreshToken, tenantId, unitId, organizations);
    }
}
