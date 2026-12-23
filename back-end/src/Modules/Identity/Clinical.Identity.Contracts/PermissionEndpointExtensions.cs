using Microsoft.AspNetCore.Builder;

namespace Clinical.Identity.Contracts;

/// <summary>Marks an endpoint reachable by a token that has no tenant (<c>tid</c>) yet.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class AllowWithoutTenantAttribute : Attribute;

public static class PermissionEndpointExtensions
{
    public const string PolicyPrefix = "perm:";

    public const char AnyOfSeparator = '|';

    /// <summary>Requires a permission checked on the server against the user membership in the active unit.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(PolicyPrefix + permission);

    /// <summary>Requires at least one of the permissions (the policy name joins them with <see cref="AnyOfSeparator"/>).</summary>
    public static TBuilder RequireAnyPermission<TBuilder>(this TBuilder builder, params string[] permissions)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(PolicyPrefix + string.Join(AnyOfSeparator, permissions));

    public static TBuilder AllowWithoutTenant<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new AllowWithoutTenantAttribute());
}
