using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Clinical.Identity.Authorization;

/// <summary>Checks the permission against the membership in the token unit, read from the database on every request.</summary>
internal sealed class PermissionHandler(IUserAccess access, IPatientAccountLinks links) : AuthorizationHandler<PermissionRequirement>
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

        var cancellationToken = httpContext?.RequestAborted ?? CancellationToken.None;
        var wanted = requirement.Permission.Split(PermissionEndpointExtensions.AnyOfSeparator);
        var permissions = await access.GetPermissionsAsync(cancellationToken);
        if (wanted.Any(permissions.Contains))
        {
            context.Succeed(requirement);
            return;
        }

        // privacy.self and scheduling.self are never part of a role: they come from an account linked to a patient of the active organization.
        if ((wanted.Contains(Permissions.PrivacySelf) || wanted.Contains(Permissions.SchedulingSelf))
            && tenantId is { } tenant
            && context.User.UserId() is { } userId
            && await links.IsLinkedAsync(tenant, userId, cancellationToken))
        {
            context.Succeed(requirement);
        }
    }
}
