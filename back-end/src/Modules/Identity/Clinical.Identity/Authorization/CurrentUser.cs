using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Http;

namespace Clinical.Identity.Authorization;

internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId => httpContextAccessor.HttpContext?.User.UserId();

    public Guid? TenantId => httpContextAccessor.HttpContext?.User.TenantId();

    public Guid? UnitId => httpContextAccessor.HttpContext?.User.UnitId();
}
