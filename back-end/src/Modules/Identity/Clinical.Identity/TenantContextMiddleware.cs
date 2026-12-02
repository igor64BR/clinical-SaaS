using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Clinical.Identity;

/// <summary>Fills the scoped tenant context from the validated token. The only source of tenant and user in a request.</summary>
internal sealed class TenantContextMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context, TenantContext tenantContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            tenantContext.TenantId = context.User.TenantId();
            tenantContext.UserId = context.User.UserId();
        }

        return next(context);
    }
}

public static class TenantContextApplicationBuilderExtensions
{
    public static IApplicationBuilder UseTenantContext(this IApplicationBuilder app) => app.UseMiddleware<TenantContextMiddleware>();
}
