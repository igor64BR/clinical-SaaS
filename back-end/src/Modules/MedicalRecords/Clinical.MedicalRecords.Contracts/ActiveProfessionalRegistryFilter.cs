using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Clinical.MedicalRecords.Contracts;

/// <summary>
/// RN-22 on a clinical write route: answers 403 <c>professional_registry_inactive</c> before the handler runs when the caller has
/// no active professional registry. The reason is handed to <see cref="DeniedResponseAuditFilter"/>, which writes the single audit row.
/// </summary>
/// <summary>Endpoint metadata so tests can prove every clinical write route is covered.</summary>
public sealed record RequiresActiveProfessionalRegistryMetadata;

public sealed class ActiveProfessionalRegistryFilter(ICurrentUser user, IProfessionalRegistryGate gate) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (user is not { TenantId: { } tenantId, UserId: { } userId }
            || !await gate.IsActiveAsync(tenantId, userId, context.HttpContext.RequestAborted))
        {
            context.HttpContext.Items[ProfessionalRegistryErrors.DenialReasonItem] = ProfessionalRegistryErrors.InactiveCode;
            return ProfessionalRegistryErrors.InactiveProblem();
        }

        return await next(context);
    }
}

public static class ActiveProfessionalRegistryExtensions
{
    /// <summary>Marks a clinical WRITE route. Reads must not use it: an inactive registry keeps its own history readable.</summary>
    public static RouteHandlerBuilder RequireActiveProfessionalRegistry(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter<ActiveProfessionalRegistryFilter>()
            .WithMetadata(new RequiresActiveProfessionalRegistryMetadata())
            .ProducesProblem(StatusCodes.Status403Forbidden);
}
