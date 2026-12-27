using Clinical.Catalog.Contracts;
using Clinical.Organizations.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.PublicSearch.Pages;

public static class PublicPageEndpoints
{
    public const string RateLimitPolicy = "public-page";

    public const string CachePolicy = "public-page";

    /// <summary>Seconds browsers and the output cache keep a public page.</summary>
    public const int CacheSeconds = 60;

    public static IEndpointRouteBuilder MapPublicPageEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/public/organizations/{slug}", GetAsync)
            .WithTags("Public")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicy)
            .CacheOutput(CachePolicy)
            .Produces<PublicOrganizationPageResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return routes;
    }

    private static async Task<IResult> GetAsync(
        string slug,
        HttpContext http,
        IPublicOrganizationDirectory organizations,
        ICatalogDirectory catalog,
        CancellationToken cancellationToken)
    {
        if (slug.Length > 60)
        {
            return Results.NotFound();
        }

        var organization = await organizations.FindBySlugAsync(slug, cancellationToken);
        if (organization is null)
        {
            return Results.NotFound();
        }

        var services = await catalog.ListActiveServicesAsync(organization.TenantId, cancellationToken);
        http.Response.Headers.CacheControl = $"public, max-age={CacheSeconds}";
        return Results.Ok(new PublicOrganizationPageResponse(
            organization.Name,
            organization.Slug,
            [.. organization.Units.Select(unit => new PublicUnitResponse(
                unit.Id, unit.Name, unit.Street, unit.Number, unit.Complement, unit.District, unit.City, unit.State, unit.Cep, unit.Phone, unit.WhatsApp))],
            [.. services.Select(service => new PublicServiceResponse(service.Id, service.Name, service.DurationMinutes))]));
    }
}
