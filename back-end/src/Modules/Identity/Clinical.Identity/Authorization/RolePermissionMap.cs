using Clinical.Identity.Contracts;

namespace Clinical.Identity.Authorization;

/// <summary>Static role to permission map. Admin, secretary and super admin never hold clinical permissions.</summary>
public static class RolePermissionMap
{
    private static readonly Dictionary<TeamRole, IReadOnlySet<string>> Map =
        new()
        {
            [TeamRole.Secretary] = new HashSet<string> { Permissions.UnitsRead, Permissions.PatientsRead, Permissions.PatientsWrite, Permissions.PatientsChangeDocument, Permissions.CatalogRead, Permissions.SchedulingRead, Permissions.SchedulingWrite, Permissions.SchedulingWriteUnit, Permissions.PaymentsRead, Permissions.PaymentsWrite, Permissions.NotificationsRead, Permissions.IndicatorsRead, Permissions.PrivacyRequestsManage },
            [TeamRole.Clinician] = new HashSet<string> { Permissions.UnitsRead, Permissions.ClinicalRecordsRead, Permissions.PatientsRead, Permissions.PatientsWrite, Permissions.CatalogRead, Permissions.SchedulingRead, Permissions.SchedulingWrite, Permissions.MedicalRecordsRead, Permissions.MedicalRecordsWrite, Permissions.DentistryRead, Permissions.DentistryWrite, Permissions.NotificationsRead, Permissions.IndicatorsRead },
            [TeamRole.Admin] = new HashSet<string> { Permissions.UnitsRead, Permissions.UnitsManage, Permissions.PatientsRead, Permissions.PatientsWrite, Permissions.PatientsChangeDocument, Permissions.CatalogRead, Permissions.CatalogManage, Permissions.SchedulingRead, Permissions.SchedulingWrite, Permissions.SchedulingWriteUnit, Permissions.SchedulingManageHours, Permissions.DentistryCatalogManage, Permissions.PaymentsRead, Permissions.PaymentsWrite, Permissions.NotificationsRead, Permissions.IndicatorsRead, Permissions.PrivacyRequestsManage, Permissions.PrivacyErase, Permissions.InvitationsManage, Permissions.ProfessionalRegistriesManage },
        };

    public static IReadOnlySet<string> For(TeamRole role) => Map[role];

    /// <summary>Union of the permissions of every role the user holds in the unit.</summary>
    public static IReadOnlySet<string> For(IEnumerable<TeamRole> roles) =>
        roles.SelectMany(role => For(role)).ToHashSet(StringComparer.Ordinal);
}
