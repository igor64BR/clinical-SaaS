namespace Clinical.Identity.Contracts;

/// <summary>Permission catalog. Roles map to permissions in code (<c>RolePermissionMap</c>), never in the token.</summary>
public static class Permissions
{
    /// <summary>Any authenticated user (patient, super admin, team). Not part of any role.</summary>
    public const string Authenticated = "authenticated";

    public const string UnitsRead = "units.read";

    public const string UnitsManage = "units.manage";

    /// <summary>Identified clinical data. Only the clinician role holds it (repo rule 10).</summary>
    public const string ClinicalRecordsRead = "clinical-records.read";

    /// <summary>Reads the patient registry of the whole organization (registry data, not clinical data).</summary>
    public const string PatientsRead = "patients.read";

    public const string PatientsWrite = "patients.write";

    /// <summary>Changes the CPF of a patient and verifies guardian documents. Secretary and admin only.</summary>
    public const string PatientsChangeDocument = "patients.change-document";

    /// <summary>Reads the service catalog (not clinical data).</summary>
    public const string CatalogRead = "catalog.read";

    /// <summary>Creates, edits and deactivates services and sets enabled clinicians. Admin only.</summary>
    public const string CatalogManage = "catalog.manage";

    public static IReadOnlyList<string> All { get; } =
        [UnitsRead, UnitsManage, ClinicalRecordsRead, PatientsRead, PatientsWrite, PatientsChangeDocument, CatalogRead, CatalogManage];
}
