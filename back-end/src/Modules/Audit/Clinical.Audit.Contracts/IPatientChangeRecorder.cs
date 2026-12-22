namespace Clinical.Audit.Contracts;

/// <summary>
/// One write on the patient registry. Carries the opaque patient id and the names of changed fields,
/// never values or personal data (RNF-SEG-08).
/// </summary>
public sealed record PatientChangeEntry(
    Guid TenantId,
    Guid? UserId,
    Guid? UnitId,
    Guid PatientId,
    string Action,
    IReadOnlyCollection<string> ChangedFields);

public interface IPatientChangeRecorder
{
    Task RecordAsync(PatientChangeEntry entry, CancellationToken cancellationToken);
}
