using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Indicators;

public static class IndicatorsEndpoints
{
    public static IEndpointRouteBuilder MapIndicatorsEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/indicators").WithTags("Indicators");

        group.MapGet("/", GetAsync)
            .RequirePermission(Permissions.IndicatorsRead)
            .Produces<IndicatorsResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/preferences", GetPreferencesAsync)
            .RequirePermission(Permissions.IndicatorsRead)
            .Produces<IndicatorPreferencesResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPut("/preferences", PutPreferencesAsync)
            .RequirePermission(Permissions.IndicatorsRead)
            .Produces<IndicatorPreferencesResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        return routes;
    }

    private static async Task<IResult> GetAsync(
        string? period,
        DateOnly? from,
        DateOnly? to,
        DateOnly? reference,
        Guid? clinicianUserId,
        Guid? serviceId,
        IndicatorsService service,
        CancellationToken cancellationToken)
    {
        if (service.Scope is not { } scope || await service.TodayAsync(scope, cancellationToken) is not { } today)
        {
            return Results.NotFound();
        }

        var error = PeriodCalculator.TryResolve(period, reference ?? today, from, to, out var current, out var previous);
        if (error != PeriodError.None)
        {
            return Invalid(error);
        }

        return Results.Ok(await service.ComputeAsync(scope, period!, current, previous, clinicianUserId, serviceId, cancellationToken));
    }

    private static async Task<IResult> GetPreferencesAsync(IndicatorsService service, CancellationToken cancellationToken) =>
        service.Scope is { } scope
            ? Results.Ok(await service.GetPreferencesAsync(scope, cancellationToken))
            : Results.NotFound();

    private static async Task<IResult> PutPreferencesAsync(IndicatorPreferencesRequest request, IndicatorsService service, CancellationToken cancellationToken)
    {
        if (service.Scope is not { } scope)
        {
            return Results.NotFound();
        }

        var error = PeriodCalculator.TryResolve(request.Period, DateOnly.MinValue.AddYears(1), request.From, request.To, out _, out _);
        if (error != PeriodError.None)
        {
            return Invalid(error);
        }

        var isCustom = request.Period == IndicatorPeriods.Custom;
        var value = new IndicatorPreferencesResponse(request.Period!, request.ClinicianUserId, request.ServiceId, isCustom ? request.From : null, isCustom ? request.To : null);
        await service.SavePreferencesAsync(scope, value, cancellationToken);
        return Results.Ok(value);
    }

    private static IResult Invalid(PeriodError error)
    {
        var (field, message) = error switch
        {
            PeriodError.UnknownPeriod => ("period", "Period must be week, month, quarter, semester, year or custom."),
            PeriodError.CustomNeedsDates => ("from", "Custom period needs from and to."),
            PeriodError.CustomEndBeforeStart => ("to", "To must not be before from."),
            _ => ("to", $"Custom period is limited to {IndicatorPeriods.MaxCustomDays} days."),
        };
        return Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
    }
}
