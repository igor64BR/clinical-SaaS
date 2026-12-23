namespace Clinical.Audit.Contracts;

/// <summary>
/// One read, write or denied attempt on clinical data (RF-PRO-08). Patient by opaque id; never content,
/// names or values (RNF-SEG-08).
/// </summary>
/// <param name="PatientId">Opaque patient id. Null when the route has no patient (for example the form template).</param>
/// <param name="Resource">Kind of clinical resource, for example <c>medical-record</c>.</param>
/// <param name="Action"><c>read</c>, <c>create</c> or <c>denied</c>.</param>
public sealed record ClinicalAccessEntry(
    Guid TenantId,
    Guid? UserId,
    Guid? UnitId,
    Guid? PatientId,
    string Resource,
    string Action);

public interface IClinicalAccessRecorder
{
    Task RecordAsync(ClinicalAccessEntry entry, CancellationToken cancellationToken);
}
