using Clinical.Identity.Contracts;
using Clinical.Patients.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Patients.Privacy;

/// <summary>
/// Finds the patient the signed in account acts for: the own linked record or, for a legal guardian (RN-37), a minor with a
/// verified guardianship. The account always comes from the token, never from input.
/// </summary>
internal sealed class SubjectResolver(PatientsDbContext db, ICurrentUser user)
{
    public sealed record Subject(Patient Own, Patient Target);

    public async Task<(Subject? Subject, IResult? Failure)> ResolveAsync(Guid? patientId, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId)
        {
            return (null, Results.Unauthorized());
        }

        var own = await db.Patients.AsNoTracking().FirstOrDefaultAsync(patient => patient.UserId == userId, cancellationToken);
        if (own is null)
        {
            return (null, Results.Forbid());
        }

        if (patientId is null || patientId == own.Id)
        {
            return (new Subject(own, own), null);
        }

        var ownId = own.Id;
        var target = await db.Patients.AsNoTracking()
            .Where(patient => patient.Id == patientId)
            .Where(patient => db.Guardianships.Any(link => link.PatientId == patient.Id && link.GuardianPatientId == ownId && link.Status == Guardianship.Verified))
            .FirstOrDefaultAsync(cancellationToken);
        return target is null ? (null, Results.NotFound()) : (new Subject(own, target), null);
    }
}
