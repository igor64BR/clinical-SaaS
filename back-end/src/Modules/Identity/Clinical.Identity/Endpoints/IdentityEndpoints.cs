using Clinical.Identity.Invitations;
using Clinical.Identity.ProfessionalRegistries;
using Clinical.Identity.Recovery;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Identity.Endpoints;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapAuthEndpoints().MapPasswordRecoveryEndpoints().MapInvitationEndpoints().MapProfessionalRegistryEndpoints().MapMeEndpoints();
}
