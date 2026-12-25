namespace Clinical.Audit.Contracts;

/// <summary>One access to the data of a patient, as recorded. Never carries clinical content.</summary>
/// <param name="Kind"><c>clinical</c> (read or write of clinical data) or <c>registry</c> (write on the registry).</param>
public sealed record AccessLogRow(DateTimeOffset OccurredAt, Guid? UserId, Guid? UnitId, string Kind, string Resource, string Action);

public sealed record AccessLogRows(int Total, IReadOnlyList<AccessLogRow> Items);

/// <summary>Reads the access trail of one patient for the data subject (LGPD art. 9). Runs in the request tenant, so RLS applies.</summary>
public interface IAccessLogReader
{
    Task<AccessLogRows> ListAsync(Guid patientId, int skip, int take, CancellationToken cancellationToken);
}
