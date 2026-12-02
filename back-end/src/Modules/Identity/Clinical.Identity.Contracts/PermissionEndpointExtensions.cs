using Microsoft.AspNetCore.Builder;

namespace Clinical.Identity.Contracts;

/// <summary>Marks an endpoint reachable by a token that has no tenant (<c>tid</c>) yet.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class AllowWithoutTenantAttribute : Attribute;

public static class PermissionEndpointExtensions
{
    public const string PolicyPrefix = "perm:";

    /// <summary>Requires a permission checked on the server against the user membership in the active unit.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(PolicyPrefix + permission);

    public static TBuilder AllowWithoutTenant<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new AllowWithoutTenantAttribute());
}
