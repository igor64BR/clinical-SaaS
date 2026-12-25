using System.Data.Common;

namespace Clinical.SharedKernel.Privacy;

/// <summary>
/// A module contribution to the data export of one patient (LGPD art. 18 II). Runs in the request scope, so the tenant of the
/// caller and RLS apply. The module returns plain serializable data of its own tables.
/// </summary>
public interface IPatientDataSource
{
    /// <summary>Name of the section in the export file, lower snake case.</summary>
    string Section { get; }

    Task<object> ExportAsync(Guid patientId, CancellationToken cancellationToken);
}

/// <summary>
/// A module step of the erasure of one patient. The module keeps what the law requires and cleans the rest. The step MUST
/// write inside <paramref name="transaction"/> (see <c>SharedTransaction.JoinAsync</c>) and never commit: the erasure is
/// all or nothing.
/// </summary>
public interface IPatientErasureStep
{
    Task EraseAsync(Guid patientId, DateTimeOffset now, DbTransaction transaction, CancellationToken cancellationToken);
}
