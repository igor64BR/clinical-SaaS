using Clinical.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Platform;

/// <summary>Counts and sums only. No patient identifier. Consultation and revenue metrics are null when <see cref="Suppressed"/> (RN-30).</summary>
public sealed record PlatformPeriodIndicators(
    DateOnly From,
    DateOnly To,
    bool Suppressed,
    long? Scheduled,
    long? Completed,
    long? CancelledByPatient,
    long? CancelledByClinic,
    long? NoShows,
    long? NetRevenueCents,
    long Payments,
    long IntegrationFailures);

/// <summary>Current snapshot plus both periods. <c>ActiveOrganizations</c> is null in an organization slice.</summary>
public sealed record PlatformIndicatorsResponse(
    Guid? OrganizationId,
    long? ActiveOrganizations,
    long ActiveUsers,
    PlatformPeriodIndicators Current,
    PlatformPeriodIndicators Previous);

internal sealed record AppointmentAggregate(long Scheduled, long Completed, long CancelledByPatient, long CancelledByClinic, long NoShow, long DistinctPatients);

internal sealed record PaymentAggregate(long Payments, long NetRevenueCents);

/// <summary>Reads the aggregate functions of the <c>platform</c> schema as <c>clinical_platform</c>.</summary>
internal sealed class PlatformIndicatorsService(PlatformDbContext db)
{
    /// <summary>Distinct patients below which consultation and revenue figures are hidden (RN-30).</summary>
    public const int MinPatients = 5;

    public const int MaxDays = 366;

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static Dictionary<string, string[]>? Validate(DateOnly? from, DateOnly? to)
    {
        if (from is null || to is null)
        {
            return new() { ["period"] = ["Both from and to are required."] };
        }

        if (to < from)
        {
            return new() { ["period"] = ["The end must not be before the start."] };
        }

        return to.Value.DayNumber - from.Value.DayNumber + 1 > MaxDays
            ? new() { ["period"] = [$"The period must not exceed {MaxDays} days."] }
            : null;
    }

    public async Task<PlatformIndicatorsResponse?> ComputeAsync(DateOnly from, DateOnly to, Guid? organizationId, CancellationToken cancellationToken)
    {
        long? activeOrganizations = null;
        long activeUsers;
        if (organizationId is { } id)
        {
            var organization = await db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
            if (organization is null)
            {
                return null;
            }

            activeUsers = organization.UserCount;
        }
        else
        {
            var overview = await db.Overview.AsNoTracking().FirstAsync(cancellationToken);
            activeOrganizations = overview.ActiveOrganizations;
            activeUsers = overview.ActiveUsers;
        }

        var days = to.DayNumber - from.DayNumber + 1;
        return new PlatformIndicatorsResponse(
            organizationId,
            activeOrganizations,
            activeUsers,
            await PeriodAsync(from, to, organizationId, cancellationToken),
            await PeriodAsync(from.AddDays(-days), from.AddDays(-1), organizationId, cancellationToken));
    }

    private async Task<PlatformPeriodIndicators> PeriodAsync(DateOnly from, DateOnly to, Guid? tenant, CancellationToken cancellationToken)
    {
        var fromUtc = ToUtc(from);
        var toUtc = ToUtc(to.AddDays(1));

        var appointments = await db.Database
            .SqlQuery<AppointmentAggregate>($"""
                SELECT scheduled AS "Scheduled", completed AS "Completed", cancelled_by_patient AS "CancelledByPatient",
                       cancelled_by_clinic AS "CancelledByClinic", no_show AS "NoShow", distinct_patients AS "DistinctPatients"
                FROM platform.appointment_indicators({fromUtc}, {toUtc}, {tenant})
                """)
            .SingleAsync(cancellationToken);
        var payments = await db.Database
            .SqlQuery<PaymentAggregate>($"""
                SELECT payments AS "Payments", net_revenue_cents AS "NetRevenueCents"
                FROM platform.payment_indicators({fromUtc}, {toUtc}, {tenant})
                """)
            .SingleAsync(cancellationToken);
        var failures = await db.Database
            .SqlQuery<long>($"""SELECT platform.integration_failures({fromUtc}, {toUtc}, {tenant}) AS "Value" """)
            .SingleAsync(cancellationToken);

        return appointments.DistinctPatients < MinPatients
            ? new PlatformPeriodIndicators(from, to, true, null, null, null, null, null, null, payments.Payments, failures)
            : new PlatformPeriodIndicators(
                from,
                to,
                false,
                appointments.Scheduled,
                appointments.Completed,
                appointments.CancelledByPatient,
                appointments.CancelledByClinic,
                appointments.NoShow,
                payments.NetRevenueCents,
                payments.Payments,
                failures);
    }

    private static DateTimeOffset ToUtc(DateOnly date)
    {
        var local = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
