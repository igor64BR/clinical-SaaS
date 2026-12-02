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

    public static IReadOnlyList<string> All { get; } = [UnitsRead, UnitsManage, ClinicalRecordsRead];
}
