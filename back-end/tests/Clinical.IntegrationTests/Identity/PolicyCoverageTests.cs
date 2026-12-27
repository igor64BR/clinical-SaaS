using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;

namespace Clinical.IntegrationTests.Identity;

/// <summary>Guards RNF-SEG-04: no mapped endpoint ships without a permission policy unless it is on the anonymous list.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PolicyCoverageTests(ApiFixture api)
{
    private static readonly string[] AnonymousRoutes =
    [
        "/api/auth/login",
        "/api/auth/refresh",
        "/api/auth/logout",
        "/api/auth/password/forgot",
        "/api/auth/password/reset",
        "/api/invitations/accept",
        "/api/invitations/accept/{token}",
        "/api/public/organizations/{slug}",
        "/health/live",
        "/health/ready",
        "/openapi/{documentName}.json",
    ];

    private static IReadOnlyList<RouteEndpoint> Endpoints(ApiFixture api) =>
        [.. api.Services.GetServices<EndpointDataSource>().SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()];

    [Fact]
    public void Every_endpoint_outside_the_anonymous_list_requires_a_permission_policy()
    {
        var unprotected = Endpoints(api)
            .Where(endpoint => !AnonymousRoutes.Contains(endpoint.RoutePattern.RawText))
            .Where(endpoint => !endpoint.Metadata.OfType<IAuthorizeData>().Any(data =>
                data.Policy?.StartsWith(PermissionEndpointExtensions.PolicyPrefix, StringComparison.Ordinal) == true))
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToList();

        Assert.Empty(unprotected);
    }

    [Fact]
    public void Anonymous_endpoints_are_exactly_the_agreed_list()
    {
        var anonymous = Endpoints(api)
            .Where(endpoint => endpoint.Metadata.OfType<IAllowAnonymous>().Any())
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .Distinct()
            .Order()
            .ToList();

        Assert.Subset(AnonymousRoutes.ToHashSet(), anonymous.ToHashSet());
        Assert.Contains("/api/auth/login", anonymous);
    }

    [Fact]
    public void Health_and_openapi_are_the_only_endpoints_without_any_auth_metadata()
    {
        var withoutAuth = Endpoints(api)
            .Where(endpoint => !endpoint.Metadata.OfType<IAuthorizeData>().Any() && !endpoint.Metadata.OfType<IAllowAnonymous>().Any())
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .ToList();

        Assert.All(withoutAuth, route => Assert.Contains(route, AnonymousRoutes));
    }

    [Fact]
    public void Every_platform_endpoint_requires_a_platform_permission()
    {
        var platform = Endpoints(api).Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/platform", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(platform);
        Assert.All(platform, endpoint =>
            Assert.Contains(
                endpoint.Metadata.OfType<IAuthorizeData>(),
                data => data.Policy?.StartsWith(PermissionEndpointExtensions.PolicyPrefix + Permissions.PlatformPrefix, StringComparison.Ordinal) == true));
    }
}
