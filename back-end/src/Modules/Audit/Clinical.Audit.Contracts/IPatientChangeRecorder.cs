using System.Data.Common;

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

    /// <summary>Records inside a transaction owned by the caller: the trail commits or rolls back with the change.</summary>
    Task RecordAsync(PatientChangeEntry entry, DbTransaction transaction, CancellationToken cancellationToken);
}
