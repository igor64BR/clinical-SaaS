using Clinical.Identity.Persistence;
using Clinical.Organizations.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Identity;

/// <summary>
/// Cuts the session of a suspended organization on the next request: the token is still valid, the tenant is not.
/// The status is read on every request (no cache), so a suspension takes effect at once. The super admin is exempt.
/// </summary>
internal sealed class SuspendedOrganizationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IOrganizationStatus status, IdentityDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && context.User.TenantId() is { } tenantId
            && await status.IsSuspendedAsync(tenantId, context.RequestAborted)
            && context.User.UserId() is { } userId
            && !await db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsPlatformAdmin, context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(
                new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Organization suspended" },
                context.RequestAborted);
            return;
        }

        await next(context);
    }
}

public static class SuspendedOrganizationApplicationBuilderExtensions
{
    /// <summary>Place after <c>UseTenantContext</c>.</summary>
    public static IApplicationBuilder UseSuspendedOrganizationGuard(this IApplicationBuilder app) => app.UseMiddleware<SuspendedOrganizationMiddleware>();
}
