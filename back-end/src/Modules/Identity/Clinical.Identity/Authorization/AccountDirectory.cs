using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Clinical.Identity.Authorization;

/// <summary>Cross-module account lookup by verified e-mail.</summary>
internal sealed class AccountDirectory(UserManager<AppUser> users) : IAccountDirectory
{
    public async Task<Guid?> FindIdByVerifiedEmailAsync(string email, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        return user is { EmailConfirmed: true } ? user.Id : null;
    }
}
