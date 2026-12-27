using Microsoft.AspNetCore.Http;

namespace Clinical.Identity.Contracts;

/// <summary>RN-22: only a clinician with an active professional registry writes clinical data.</summary>
public interface IProfessionalRegistryGate
{
    /// <summary>True when the user has an active registry in the tenant. Other-tenant data is never visible.</summary>
    Task<bool> IsActiveAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);
}

/// <summary>Stable error code of the 403 answered when the registry is not active.</summary>
public static class ProfessionalRegistryErrors
{
    public const string InactiveCode = "professional_registry_inactive";

    /// <summary><c>HttpContext.Items</c> key the audit filter reads to record the denial reason.</summary>
    public const string DenialReasonItem = "denial-reason";

    public static IResult InactiveProblem() => Results.Problem(
        statusCode: StatusCodes.Status403Forbidden,
        title: "Professional registry is not active",
        extensions: new Dictionary<string, object?> { ["code"] = InactiveCode });
}
