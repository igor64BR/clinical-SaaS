namespace Clinical.MedicalRecords.Contracts;

/// <summary>Read access to evolutions for other modules (no table access across modules). Answers carry no clinical content.</summary>
public interface IEvolutionDirectory
{
    /// <summary>True when the evolution exists in the tenant, belongs to the patient record and was written by the author.</summary>
    Task<bool> BelongsToAsync(Guid tenantId, Guid evolutionId, Guid patientId, Guid authorUserId, CancellationToken cancellationToken);
}
