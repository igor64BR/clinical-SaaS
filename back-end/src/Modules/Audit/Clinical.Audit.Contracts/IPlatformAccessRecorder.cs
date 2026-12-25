using System.Data.Common;

namespace Clinical.Audit.Contracts;

/// <summary>Outcome of one platform call.</summary>
public static class PlatformAccessResults
{
    public const string Success = "success";

    public const string Denied = "denied";

    public const string Error = "error";
}

/// <summary>
/// One call to <c>/api/platform/*</c> (D-86 audited bypass). Carries no body and no patient data.
/// <c>TargetTenantId</c> and <c>Reason</c> are filled by the endpoint through <see cref="PlatformAuditItems"/>.
/// </summary>
public sealed record PlatformAccessEntry(
    Guid? ActorUserId,
    string Action,
    Guid? TargetTenantId,
    string? Reason,
    string Method,
    string Route,
    string? TraceId,
    string Result,
    int StatusCode);

public interface IPlatformAccessRecorder
{
    Task RecordAsync(PlatformAccessEntry entry, CancellationToken cancellationToken);

    /// <summary>
    /// Appends the entry on the caller's transaction (same connection, same commit). Platform writes use it so the
    /// change and its audit row commit or roll back together.
    /// </summary>
    Task RecordAsync(DbTransaction transaction, PlatformAccessEntry entry, CancellationToken cancellationToken);
}
