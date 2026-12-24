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

    /// <summary>Reads the own notification history (never someone else's). Every team role holds it.</summary>
    public const string NotificationsRead = "notifications.read";

    public static IReadOnlyList<string> All { get; } =
    [
        UnitsRead, UnitsManage, ClinicalRecordsRead, PatientsRead, PatientsWrite, PatientsChangeDocument, CatalogRead, CatalogManage,
        SchedulingRead, SchedulingWrite, SchedulingWriteUnit, SchedulingManageHours,
        MedicalRecordsRead, MedicalRecordsWrite,
        DentistryRead, DentistryWrite, DentistryCatalogManage,
        PaymentsRead, PaymentsWrite,
        NotificationsRead,
    ];
}
