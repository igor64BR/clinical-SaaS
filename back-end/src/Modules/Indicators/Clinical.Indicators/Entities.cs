using Clinical.SharedKernel.Persistence;

namespace Clinical.Indicators;

/// <summary>Last dashboard filter of one user in one tenant. The unit is not saved: it follows the active unit.</summary>
public sealed class UserPreference : ITenantOwned
{
    public Guid TenantId { get; set; }

    public Guid UserId { get; set; }

    public string Period { get; set; } = IndicatorPeriods.Month;

    public Guid? ClinicianUserId { get; set; }

    public Guid? ServiceId { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
