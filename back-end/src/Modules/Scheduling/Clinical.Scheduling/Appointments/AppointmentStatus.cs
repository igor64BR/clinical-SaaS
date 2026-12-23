namespace Clinical.Scheduling;

/// <summary>RN-01 states. Stored as text; the exclusion constraint lists the blocking ones.</summary>
public enum AppointmentStatus
{
    AwaitingPayment,
    AwaitingConfirmation,
    Confirmed,
    Completed,
    CancelledByPatient,
    CancelledByClinic,
    NoShow,
    Expired,
}

public enum AppointmentAction
{
    Confirm,
    Reschedule,
    CancelByPatient,
    CancelByClinic,
    Complete,
    MarkNoShow,
}

/// <summary>Transitions of RN-01 that staff can trigger. Payment and expiry states are produced by later changes.</summary>
public static class AppointmentStateMachine
{
    /// <summary>States that occupy the clinician time. Must match the exclusion constraint in the migration.</summary>
    public static readonly IReadOnlyList<AppointmentStatus> Blocking =
        [AppointmentStatus.AwaitingPayment, AppointmentStatus.AwaitingConfirmation, AppointmentStatus.Confirmed, AppointmentStatus.Completed];

    public static bool TryApply(AppointmentStatus current, AppointmentAction action, out AppointmentStatus next)
    {
        (var allowed, next) = (current, action) switch
        {
            (AppointmentStatus.AwaitingConfirmation, AppointmentAction.Confirm) => (true, AppointmentStatus.Confirmed),
            (AppointmentStatus.AwaitingConfirmation or AppointmentStatus.Confirmed, AppointmentAction.Reschedule) => (true, current),
            (AppointmentStatus.AwaitingPayment or AppointmentStatus.AwaitingConfirmation or AppointmentStatus.Confirmed, AppointmentAction.CancelByPatient) => (true, AppointmentStatus.CancelledByPatient),
            (AppointmentStatus.AwaitingPayment or AppointmentStatus.AwaitingConfirmation or AppointmentStatus.Confirmed, AppointmentAction.CancelByClinic) => (true, AppointmentStatus.CancelledByClinic),
            (AppointmentStatus.Confirmed, AppointmentAction.Complete) => (true, AppointmentStatus.Completed),
            (AppointmentStatus.Confirmed, AppointmentAction.MarkNoShow) => (true, AppointmentStatus.NoShow),
            _ => (false, current),
        };
        return allowed;
    }
}
