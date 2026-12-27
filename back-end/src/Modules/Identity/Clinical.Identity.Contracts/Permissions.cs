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

    /// <summary>Reads the agenda of the active unit: working hours, availability, appointments (no clinical content).</summary>
    public const string SchedulingRead = "scheduling.read";

    /// <summary>Writes appointments (and, for a clinician, own working hours). Without <see cref="SchedulingWriteUnit"/> only the own agenda.</summary>
    public const string SchedulingWrite = "scheduling.write";

    /// <summary>Writes the agenda of any clinician of the unit. Secretary and admin.</summary>
    public const string SchedulingWriteUnit = "scheduling.write-unit";

    /// <summary>Edits working hours and exceptions of any clinician or of the whole unit. Admin only.</summary>
    public const string SchedulingManageHours = "scheduling.manage-hours";

    /// <summary>Reads the medical record (anamnesis, evolutions, alerts) of a patient of the active unit. Clinician only.</summary>
    public const string MedicalRecordsRead = "medical-records.read";

    /// <summary>Writes anamnesis, evolutions and addenda. Clinician only.</summary>
    public const string MedicalRecordsWrite = "medical-records.write";

    /// <summary>Reads the odontogram and treatment plans of a patient of the active unit. Clinician only.</summary>
    public const string DentistryRead = "dentistry.read";

    /// <summary>Writes odontogram entries and treatment plans. Clinician only.</summary>
    public const string DentistryWrite = "dentistry.write";

    /// <summary>Creates, edits and deactivates the procedure catalog of the active unit. Unit admin only (not clinical data).</summary>
    public const string DentistryCatalogManage = "dentistry.catalog.manage";

    /// <summary>Reads charges, payments, refunds and the ledger of the active unit (financial, never clinical). Secretary and admin.</summary>
    public const string PaymentsRead = "payments.read";

    /// <summary>Registers counter payments and manual refunds in the active unit. Secretary and admin.</summary>
    public const string PaymentsWrite = "payments.write";

    /// <summary>Lists, opens and resolves data subject requests (LGPD) and links accounts to patient records. Secretary and admin; never reads clinical data.</summary>
    public const string PrivacyRequestsManage = "privacy-requests.manage";

    /// <summary>Executes the anonymization of a patient (erasure request). Unit admin only.</summary>
    public const string PrivacyErase = "privacy.erase";

    /// <summary>Acts on the own data (consent, requests, export download, access log). Held by an account linked to a patient of the active organization, never by a role.</summary>
    public const string PrivacySelf = "privacy.self";

    /// <summary>Self service scheduling (availability, own appointments, book, cancel, reschedule). Held by an account linked to a patient of the active organization, never by a role.</summary>
    public const string SchedulingSelf = "scheduling.self";

    /// <summary>Reads the own notification history (never someone else's). Every team role holds it.</summary>
    public const string NotificationsRead = "notifications.read";

    /// <summary>Invites, lists, resends and revokes team invitations of the organization. Admin only.</summary>
    public const string InvitationsManage = "invitations.manage";

    /// <summary>Registers, validates and inactivates the professional registry (CRO/UF) of clinicians (RF-IAM-14). Unit admin only; never reads clinical data.</summary>
    public const string ProfessionalRegistriesManage = "professional-registries.manage";

    /// <summary>Reads the indicators of the active unit. Secretary, clinician and admin; revenue is scoped by role inside the endpoint.</summary>
    public const string IndicatorsRead = "indicators.read";

    /// <summary>Lists and reads organizations across tenants through the platform views. Super admin only (global flag).</summary>
    public const string PlatformOrganizationsRead = "platform.organizations.read";

    /// <summary>Creates, suspends and reactivates organizations. Super admin only.</summary>
    public const string PlatformOrganizationsManage = "platform.organizations.manage";

    /// <summary>Reads the platform audit trail. Super admin only.</summary>
    public const string PlatformAuditRead = "platform.audit.read";

    /// <summary>Support view of the registry data of one organization (team and units, never patients). Needs a reason.</summary>
    public const string PlatformSupportAccess = "platform.support-access";

    /// <summary>Prefix shared by every platform permission. Granted by the global super admin flag only, never by a unit role.</summary>
    public const string PlatformPrefix = "platform.";

    /// <summary>Permissions of the super admin flag. Never clinical, never unit scoped.</summary>
    public static IReadOnlyList<string> Platform { get; } =
    [
        PlatformOrganizationsRead, PlatformOrganizationsManage, PlatformAuditRead, PlatformSupportAccess,
    ];

    /// <summary>Permissions a unit role can hold. Platform permissions are deliberately not in this list.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        UnitsRead, UnitsManage, ClinicalRecordsRead, PatientsRead, PatientsWrite, PatientsChangeDocument, CatalogRead, CatalogManage,
        SchedulingRead, SchedulingWrite, SchedulingWriteUnit, SchedulingManageHours,
        MedicalRecordsRead, MedicalRecordsWrite,
        DentistryRead, DentistryWrite, DentistryCatalogManage,
        PaymentsRead, PaymentsWrite,
        NotificationsRead, IndicatorsRead,
        PrivacyRequestsManage, PrivacyErase,
        InvitationsManage, ProfessionalRegistriesManage,
    ];
}
