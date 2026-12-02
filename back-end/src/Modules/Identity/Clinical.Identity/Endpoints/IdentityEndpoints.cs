using Microsoft.AspNetCore.Routing;

namespace Clinical.Identity.Endpoints;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapAuthEndpoints().MapMeEndpoints();
}
