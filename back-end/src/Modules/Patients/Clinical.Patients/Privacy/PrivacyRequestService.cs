using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Patients.Privacy;

/// <summary>Opening and presenting data subject requests. Resolution rules live in the endpoints, close to the permission checks.</summary>
internal sealed class PrivacyRequestService(
    PatientsDbContext db,
    ExportService exports,
    IPatientChangeRecorder audit,
    ICurrentUser user,
    TimeProvider clock)
{
    private const int MaxDetailsLength = 2000;
    private static readonly string[] Types = [DataSubjectRequest.Export, DataSubjectRequest.Erasure, DataSubjectRequest.Correction];

    public async Task<(DataSubjectRequest? Request, IResult? Failure)> OpenAsync(Patient patient, string? type, string? details, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (type is null || !Types.Contains(type))
        {
            errors["type"] = ["Type must be export, erasure or correction."];
        }

        var text = string.IsNullOrWhiteSpace(details) ? null : details.Trim();
        if (text is { Length: > MaxDetailsLength })
        {
            errors["details"] = [$"Details must have at most {MaxDetailsLength} characters."];
        }

        if (type == DataSubjectRequest.Correction && text is null)
        {
            errors["details"] = ["Say what must be corrected."];
        }

        if (errors.Count > 0)
        {
            return (null, Results.ValidationProblem(errors));
        }

        if (patient.AnonymizedAt is not null)
        {
            return (null, Results.Problem(title: "The patient was anonymized.", statusCode: StatusCodes.Status409Conflict));
        }

        var now = clock.GetUtcNow();
        var request = new DataSubjectRequest
        {
            Id = Guid.CreateVersion7(),
            TenantId = patient.TenantId,
            PatientId = patient.Id,
            Type = type!,
            Status = DataSubjectRequest.Open,
            Details = text,
            OpenedAt = now,
            OpenedBy = user.UserId!.Value,
            DueAt = now.AddDays(DataSubjectRequest.DeadlineDays),
        };
        db.DataSubjectRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(new PatientChangeEntry(patient.TenantId, user.UserId, user.UnitId, patient.Id, "privacy_request_opened", [request.Type]), cancellationToken);

        if (request.Type == DataSubjectRequest.Export)
        {
            await exports.GenerateAsync(patient, request, cancellationToken);
        }

        return (request, null);
    }

    public async Task<IReadOnlyList<PrivacyRequestResponse>> ToResponsesAsync(IReadOnlyCollection<DataSubjectRequest> requests, CancellationToken cancellationToken)
    {
        var patientIds = requests.Select(r => r.PatientId).Distinct().ToList();
        var requestIds = requests.Select(r => r.Id).ToList();
        var names = await db.Patients.AsNoTracking().Where(p => patientIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.FullName, cancellationToken);
        var files = (await db.DataExports.AsNoTracking()
                .Where(e => requestIds.Contains(e.RequestId))
                .Select(e => new { e.RequestId, e.Id, e.ExpiresAt, e.CreatedAt })
                .ToListAsync(cancellationToken))
            .GroupBy(e => e.RequestId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(e => e.CreatedAt).First());
        return
        [
            .. requests.Select(r => new PrivacyRequestResponse(
                r.Id, r.PatientId, names.GetValueOrDefault(r.PatientId, string.Empty), r.Type, r.Status, r.Details, r.OpenedAt, r.DueAt, r.ResolvedAt, r.Response, r.LegalBasis,
                files.TryGetValue(r.Id, out var file) ? file.Id : null,
                files.TryGetValue(r.Id, out var expiring) ? expiring.ExpiresAt : null)),
        ];
    }
}
