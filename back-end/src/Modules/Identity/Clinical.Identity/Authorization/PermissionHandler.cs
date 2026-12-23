using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Clinical.Identity.Authorization;

/// <summary>Checks the permission against the membership in the token unit, read from the database on every request.</summary>
internal sealed class PermissionHandler(IUserAccess access) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var httpContext = context.Resource as HttpContext;
        var tenantId = context.User.TenantId();
        var allowsNoTenant = httpContext?.GetEndpoint()?.Metadata.GetMetadata<AllowWithoutTenantAttribute>() is not null;

        if (tenantId is null && !allowsNoTenant)
        {
            return;
        }

        if (requirement.Permission == Permissions.Authenticated)
        {
            context.Succeed(requirement);
            return;
        }

        var permissions = await access.GetPermissionsAsync(httpContext?.RequestAborted ?? CancellationToken.None);
        if (requirement.Permission.Split(PermissionEndpointExtensions.AnyOfSeparator).Any(permissions.Contains))
        {
            context.Succeed(requirement);
        }
    }
}
