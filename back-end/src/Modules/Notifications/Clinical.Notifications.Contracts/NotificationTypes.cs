namespace Clinical.Notifications.Contracts;

/// <summary>Outbox message types. Payloads carry identifiers and non-clinical values only.</summary>
public static class NotificationTypes
{
    public const string AppointmentCreated = "appointment.created";

    public const string AppointmentRescheduled = "appointment.rescheduled";

    public const string AppointmentCancelled = "appointment.cancelled";

    public const string Reminder24h = "appointment.reminder_24h";

    public const string Reminder2h = "appointment.reminder_2h";

    public const string PaymentReceipt = "payment.receipt";

    public const string RefundReceipt = "payment.refund";

    /// <summary>E-mail to the first admin of a new organization. Payload: <c>email</c>, <c>token</c>, <c>organizationName</c>.</summary>
    public const string OrganizationAdminInvite = "organization.admin-invite";

    /// <summary>E-mail to the account asked to be linked to a patient record. Payload: <c>email</c>, <c>token</c>, <c>organizationName</c>.</summary>
    public const string PatientAccountLink = "patient.account-link";

    /// <summary>E-mail to a person invited to a unit team. Payload: <c>email</c>, <c>token</c>, <c>organizationName</c>, <c>unitName</c>, <c>role</c>.</summary>
    public const string TeamInvitation = "team.invitation";

    /// <summary>Realtime only (staff of the unit). No e-mail, no history.</summary>
    public const string AgendaChanged = "agenda.changed";

    /// <summary>
    /// Realtime only (staff of the unit): the clinic cancelled an appointment that still holds money (RN-12). The refund is a
    /// manual task; the list of pending refunds is the record. Payload: <c>appointmentId</c>, <c>amountCents</c>. No patient.
    /// </summary>
    public const string RefundDue = "payment.refund_due";
}

/// <summary>Payload keys shared by producers and the dispatcher.</summary>
public static class NotificationPayload
{
    public const string AppointmentId = "appointmentId";

    public const string UnitId = "unitId";

    public const string ClinicianId = "clinicianId";

    public const string StartsAt = "startsAt";

    public const string Date = "date";

    public const string AmountCents = "amountCents";

    public const string Method = "method";

    public const string Email = "email";

    public const string Token = "token";

    public const string OrganizationName = "organizationName";

    public const string UnitName = "unitName";

    public const string Role = "role";
}
